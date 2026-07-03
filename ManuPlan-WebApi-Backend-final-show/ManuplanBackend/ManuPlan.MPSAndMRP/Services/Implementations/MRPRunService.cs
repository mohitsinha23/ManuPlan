using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.DTOs.External;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using ManuPlan.MPSAndMRP.Services.Clients;
using ManuPlan.MPSAndMRP.Services.Interfaces;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Services.Implementations
{
    public class MRPRunService : IMRPRunService
    {
        private readonly IMRPRunRepository _mrpRunRepository;
        private readonly IPlannedOrderRepository _plannedOrderRepository;
        private readonly IMPSRepository _mpsRepository;
        private readonly IGatewayHttpService _gatewayHttpService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly ILogger<MRPRunService> _logger;
        private readonly IAuditService _audit;

        public MRPRunService(IMRPRunRepository mrpRunRepository,
                             IPlannedOrderRepository plannedOrderRepository,
                             IMPSRepository mpsRepository,
                             IGatewayHttpService gatewayHttpService,
                             IHttpContextAccessor httpContextAccessor,
                             IConfiguration configuration,
                             ILogger<MRPRunService> logger,
                             IAuditService audit)
        {
            _mrpRunRepository = mrpRunRepository;
            _plannedOrderRepository = plannedOrderRepository;
            _mpsRepository = mpsRepository;
            _gatewayHttpService = gatewayHttpService;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _logger = logger;
            _audit = audit;
        }

        public async Task<IEnumerable<MRPRunResponseDTO>> GetAllAsync()
        {
            try
            {
                var runs = await _mrpRunRepository.GetAllAsync();

                return runs.Select(r =>
                    new MRPRunResponseDTO
                    {
                        RunID = r.RunID,
                        RunDate = r.RunDate,
                        ParametersJSON = ParseJson(r.ParametersJSON),
                        ResultsSummaryJSON = ParseJson(r.ResultsSummaryJSON),
                        GeneratedBy = r.GeneratedBy,
                        GeneratedAt = r.GeneratedAt,
                        Status = r.Status.ToString(),
                        PlannedOrders = null
                    }).ToList();
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. Please try again!");
            }
        }

        public async Task<MRPRunResponseDTO> GetByIdAsync(Guid id)
        {
            try
            {
                var run = await _mrpRunRepository.GetByIdAsync(id);

                if (run == null) return null;

                return new MRPRunResponseDTO
                {
                    RunID = run.RunID,
                    RunDate = run.RunDate,
                    ParametersJSON = ParseJson(run.ParametersJSON),
                    ResultsSummaryJSON = ParseJson(run.ResultsSummaryJSON),
                    GeneratedBy = run.GeneratedBy,
                    GeneratedAt = run.GeneratedAt,
                    Status = run.Status.ToString(),
                    PlannedOrders = run.PlannedOrders?
                        .Select(p => new PlannedOrderResponseDTO
                        {
                            PlanID = p.PlanID,
                            ProductID = p.ProductID,
                            Qty = p.Qty,
                            RequiredDate = p.RequiredDate,
                            SuggestedType = p.SuggestedType.ToString(),
                            Priority = p.Priority,
                            Status = p.Status.ToString(),
                            RunID = p.RunID
                        }).ToList()
                };
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable.Please Try Again!");
            }
        }

        public async Task<MRPRunResponseDTO>
    RunMRPAsync(MRPRunRequestDTO dto)
        {
            _logger.LogInformation(
                "RunMRP called — " +
                "ParametersJSON: {Json}",
                dto.ParametersJSON);

            try
            {
                var token = GetTokenFromContext();

                // Step 1 — Parameters parse karo
                MRPParameters parameters;
                try
                {
                    parameters = JsonSerializer
                        .Deserialize<MRPParameters>(
                            dto.ParametersJSON,
                            new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive
                                    = true
                            });

                    if (parameters == null)
                        throw new BusinessRuleException(
                            "ParametersJSON is in " +
                            "invalid format!");
                }
                catch (JsonException)
                {
                    throw new BusinessRuleException(
                        "ParametersJSON is not a " +
                        "valid JSON!");
                }

                // Step 2 — Validations
                if (parameters.ProductID == Guid.Empty)
                    throw new BusinessRuleException(
                        "ProductID is required!");

                if (parameters.RequiredDate.Date
                    < DateTime.UtcNow.Date)
                    throw new BusinessRuleException(
                        "RequiredDate cannot be " +
                        "a past date!");

                // Step 3 — Latest MPS fetch karo
                var mps = await _mpsRepository
                    .GetLatestByProductIdAsync(
                        parameters.ProductID);

                if (mps == null)
                    throw new BusinessRuleException(
                        "No MPS found for this " +
                        "product. Please create " +
                        "MPS first!");

                // Step 4 — DemandPlanJSON parse karo
                // No DTO — Directly parse! ✅
                decimal finalProductQty;
                try
                {
                    var weeks = JsonSerializer
                        .Deserialize
                            <Dictionary<string, decimal> > (
                            mps.DemandPlanJSON,
                            new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive
                                    = true
                            });

                    finalProductQty =
                        weeks?.Values.Sum() ?? 0;

                    if (finalProductQty <= 0)
                        throw new BusinessRuleException(
                            "Total demand from MPS " +
                            "cannot be zero or negative!");

                    _logger.LogInformation(
                        "Product {ProductId} — " +
                        "MPS found — " +
                        "DemandPlan: {Plan}, " +
                        "Total: {Total}",
                        parameters.ProductID,
                        mps.DemandPlanJSON,
                        finalProductQty);
                }
                catch (JsonException)
                {
                    throw new BusinessRuleException(
                        "DemandPlanJSON format is " +
                        "invalid in MPS record!");
                }

                // Step 5 — Multi-level BOM explosion
                // Returns aggregated Components (WO candidates) + Raw Materials (PO candidates)
                // across all BOM levels, with scrap factors applied.
                var explosion = await FetchBOMExplosionAsync(
                    parameters.ProductID, finalProductQty, token);

                if (explosion == null
                    || (!explosion.Components.Any() && !explosion.RawMaterials.Any()))
                    throw new BusinessRuleException(
                        "BOM explosion returned no requirements. " +
                        "Please ensure an active BOM is configured for this product.");

                _logger.LogInformation(
                    "Multi-level BOM explosion complete — " +
                    "MaxDepth: {Depth}, Components: {Comp}, RawMaterials: {Raw}",
                    explosion.MaxDepth,
                    explosion.Components.Count,
                    explosion.RawMaterials.Count);

                // Step 6 — UserID from token
                var generatedBy = GetUserIdFromToken();

                // Step 7 — MRPRun record banao
                var mrpRun = new MRPRun
                {
                    GeneratedBy = generatedBy,
                    ParametersJSON = dto.ParametersJSON,
                    Status = MRPRunStatus.Running,
                    RunDate = DateTime.UtcNow,
                    GeneratedAt = DateTime.UtcNow,
                    ResultsSummaryJSON = "Running..."
                };

                var created = await _mrpRunRepository
                    .CreateAsync(mrpRun);

                // Step 8 — Generate planned orders from explosion result
                var plannedOrders = new List<PlannedOrder>();
                var componentResults = new List<object>();

                // 8a — Components → WO planned orders (intermediate sub-assemblies)
                foreach (var comp in explosion.Components)
                {
                    var availableStock = await FetchComponentStockAsync(comp.ProductID, token);
                    var netQty = comp.TotalQty - availableStock;

                    componentResults.Add(new
                    {
                        ComponentID = comp.ProductID,
                        ComponentName = comp.ProductTitle,
                        ComponentSKU = comp.ProductSKU,
                        ProductType = comp.ProductType,
                        BOMLevel = comp.DeepestLevel,
                        RequiredQty = comp.TotalQty,
                        AvailableStock = availableStock,
                        NetRequirement = netQty > 0 ? netQty : 0,
                        OrderCreated = netQty > 0,
                        SuggestedType = "WO"
                    });

                    if (netQty > 0)
                    {
                        plannedOrders.Add(new PlannedOrder
                        {
                            ProductID = comp.ProductID,
                            Qty = netQty,
                            RequiredDate = parameters.RequiredDate,
                            SuggestedType = SuggestedOrderType.WO,
                            Priority = 1,
                            Status = PlannedOrderStatus.Open,
                            RunID = created.RunID
                        });
                    }
                }

                // 8b — Raw Materials → PO planned orders (leaf-level)
                foreach (var raw in explosion.RawMaterials)
                {
                    var availableStock = await FetchComponentStockAsync(raw.ProductID, token);
                    var netQty = raw.TotalQty - availableStock;

                    componentResults.Add(new
                    {
                        ComponentID = raw.ProductID,
                        ComponentName = raw.ProductTitle,
                        ComponentSKU = raw.ProductSKU,
                        ProductType = raw.ProductType,
                        BOMLevel = raw.DeepestLevel,
                        RequiredQty = raw.TotalQty,
                        AvailableStock = availableStock,
                        NetRequirement = netQty > 0 ? netQty : 0,
                        OrderCreated = netQty > 0,
                        SuggestedType = "PO"
                    });

                    if (netQty > 0)
                    {
                        plannedOrders.Add(new PlannedOrder
                        {
                            ProductID = raw.ProductID,
                            Qty = netQty,
                            RequiredDate = parameters.RequiredDate,
                            SuggestedType = SuggestedOrderType.PO,
                            Priority = 1,
                            Status = PlannedOrderStatus.Open,
                            RunID = created.RunID
                        });
                    }
                }

                // Step 9 — WO Order for the ROOT (final) product itself.
                // Explosion only returns intermediates + raws; the root product
                // (e.g. the SUV being assembled) needs its own WO.
                var woOrder = new PlannedOrder
                {
                    ProductID = parameters.ProductID,
                    Qty = finalProductQty,
                    RequiredDate = parameters.RequiredDate,
                    SuggestedType = SuggestedOrderType.WO,
                    Priority = 1,
                    Status = PlannedOrderStatus.Open,
                    RunID = created.RunID
                };

                plannedOrders.Add(woOrder);

                if (plannedOrders.Count > 0)
                {
                    await _plannedOrderRepository
                        .CreateAsync(plannedOrders);
                }

                // Step 10 — Work Orders are intentionally NOT auto-created here.
                // WO creation happens only when Planner explicitly releases a Planned Order
                // via PlannedOrderService.UpdateStatusAsync (Open → Released).
                // This preserves the correct approval workflow and prevents duplicate WOs.

                // Step 11 — Results Summary (now multi-level aware)
                var resultsSummary = new
                {
                    ProductID = parameters.ProductID,
                    MPSID = mps.MPSID,
                    FinalProductQty = finalProductQty,
                    BOMMaxDepth = explosion.MaxDepth,
                    TotalComponents = explosion.Components.Count,
                    TotalRawMaterials = explosion.RawMaterials.Count,
                    POOrdersGenerated = plannedOrders
                        .Count(p => p.SuggestedType == SuggestedOrderType.PO),
                    WOOrdersGenerated = plannedOrders
                        .Count(p => p.SuggestedType == SuggestedOrderType.WO),
                    ComponentResults = componentResults,
                    Warnings = explosion.Warnings,
                    Message = $"{plannedOrders.Count} planned orders generated " +
                              $"from {explosion.MaxDepth}-level BOM explosion."
                };

                // Step 11 — MRPRun complete karo
                created.ResultsSummaryJSON =
                    JsonSerializer.Serialize(
                        resultsSummary);
                created.Status = MRPRunStatus.Completed;

                await _mrpRunRepository
                    .UpdateAsync(created);

                _audit.Log(
                    AuditService.Actions.Created,
                    AuditService.Resources.MRPRun,
                    created.RunID.ToString(),
                    new { created.GeneratedBy, status = created.Status.ToString(), plannedOrderCount = plannedOrders.Count, parameters.ProductID });

                // Fire-and-forget: notify all stakeholders of MRP completion
                _ = SendMRPCompleteNotificationsAsync(created.RunID, plannedOrders, parameters.ProductID);

                return new MRPRunResponseDTO
                {
                    RunID = created.RunID,
                    RunDate = created.RunDate,
                    ParametersJSON = ParseJson(
                        created.ParametersJSON),
                    ResultsSummaryJSON = ParseJson(
                        created.ResultsSummaryJSON),
                    GeneratedBy = created.GeneratedBy,
                    GeneratedAt = created.GeneratedAt,
                    Status = created.Status.ToString(),
                    PlannedOrders = plannedOrders
                        .Select(p =>
                            new PlannedOrderResponseDTO
                            {
                                PlanID = p.PlanID,
                                ProductID = p.ProductID,
                                Qty = p.Qty,
                                RequiredDate =
                                    p.RequiredDate,
                                SuggestedType =
                                    p.SuggestedType
                                        .ToString(),
                                Priority = p.Priority,
                                Status = p.Status
                                    .ToString(),
                                RunID = p.RunID
                            }).ToList()
                };
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. " +
                    "Please try again!");
            }
            catch (Exception)
            {
                throw new ServiceUnavailableException(
                    "Unexpected error occurred. " +
                    "Please try again!");
            }
        }

        private object ParseJson(string jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;

            try
            {
                return JsonSerializer.Deserialize<object>(jsonString,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });
            }
            catch
            {
                return jsonString;
            }
        }

        // ============================================================
        // Multi-level BOM explosion fetch from ProductBOM service.
        // Returns aggregated Components + Raw Materials across all BOM levels.
        // ============================================================
        private async Task<BOMExplosionResultExternal?> FetchBOMExplosionAsync(
            Guid productId, decimal qty, string token)
        {
            try
            {
                var endpoint =
                    _configuration["GatewaySettings:BOMExplodeEndpoint"]
                    + $"/{productId}?qty={qty}";

                _logger.LogInformation(
                    "Fetching multi-level BOM explosion for product {ProductId}, qty {Qty}",
                    productId, qty);

                var response = await _gatewayHttpService
                    .GetAsync<BOMExplodeServiceResponse>(endpoint, token);

                if (response?.Success != true || response.Data == null)
                {
                    _logger.LogWarning(
                        "BOM explosion failed for product {ProductId}. Message: {Msg}",
                        productId, response?.Message);
                    return null;
                }

                _logger.LogInformation(
                    "BOM exploded — depth: {Depth}, components: {Comp}, raws: {Raw}, warnings: {W}",
                    response.Data.MaxDepth,
                    response.Data.Components.Count,
                    response.Data.RawMaterials.Count,
                    response.Data.Warnings.Count);

                return response.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error fetching BOM explosion for product {ProductId}", productId);
                throw new ServiceUnavailableException(
                    "Unable to fetch BOM explosion. " +
                    "Please ensure Product & BOM service is running.");
            }
        }

        private async Task<List<BOMLineItem>> FetchBOMComponentsAsync(Guid productId, string token)
        {
            try
            {
                var endpoint =
                    _configuration["GatewaySettings:BOMEndpoint"]+ $"/{productId}";

                _logger.LogInformation("Fetching BOM for product {ProductId}", productId);

                var response = await _gatewayHttpService
                    .GetAsync<BOMServiceResponse>(
                        endpoint, token);

                if (response?.Success != true || response.Data == null || !response.Data.Any())
                {
                    _logger.LogWarning("No BOM found for product " + "{ProductId}", productId);
                    return null;
                }

                // Latest Active BOM 
                var latestBOM = response.Data
                    .FirstOrDefault(b => b.Status == "Active") ?? response.Data.First();

                // LinesJSON parse
                if (latestBOM.Lines == null || !latestBOM.Lines.Any())
                {
                    _logger.LogWarning(
                        "BOM has no lines for " +
                        "product {ProductId}",
                        productId);
                    return null;
                }

                _logger.LogInformation(
                    "BOM found — Version: {Version}, " +
                    "Components: {Count}",
                    latestBOM.Version,
                    latestBOM.Lines.Count);

                return latestBOM.Lines;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error fetching BOM for " +
                    "product {ProductId}", productId);
                throw new ServiceUnavailableException(
                    "Unable to fetch BOM data. " +
                    "Please ensure Product & BOM " +
                    "service is running.");
            }
        }

        private async Task<decimal> FetchComponentStockAsync(Guid componentId, string token)
        {
            try
            {
                var endpoint =
                    _configuration[
                        "GatewaySettings:InventoryEndpoint"]
                    + $"?productId={componentId}";

                _logger.LogInformation(
                    "Fetching stock for " +
                    "component {ComponentId}",
                    componentId);

                var response = await _gatewayHttpService
                    .GetAsync<InventoryServiceResponse>(
                        endpoint, token);

                if (response?.Success != true
                    || response.Data == null
                    || !response.Data.Any())
                {
                    _logger.LogWarning(
                        "No stock found for " +
                        "component {ComponentId} — " +
                        "assuming 0",
                        componentId);
                    return 0;
                }

                var totalAvailable = response.Data
                    .Sum(i => i.AvailableQty);

                _logger.LogInformation(
                    "Component {ComponentId} — " +
                    "Available Stock: {Stock}",
                    componentId,
                    totalAvailable);

                return totalAvailable;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error fetching stock for " +
                    "component {ComponentId} — " +
                    "assuming 0",
                    componentId);
                return 0;
            }
        }

        private async Task<string> FetchComponentTitleAsync(Guid componentId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:ProductEndpoint"] + $"/{componentId}";

                var response = await _gatewayHttpService
                    .GetAsync<ProductServiceResponse>(endpoint, token);

                return response?.Data?.Title ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private string GetTokenFromContext()
        {
            var authHeader = _httpContextAccessor
                .HttpContext?.Request.Headers[
                    "Authorization"]
                .FirstOrDefault();

            if (string.IsNullOrEmpty(authHeader)
                || !authHeader.StartsWith("Bearer "))
                throw new BusinessRuleException(
                    "Authorization token is required.");

            return authHeader.Substring(7);
        }

        private Guid GetUserIdFromToken()
        {
            var userIdClaim = _httpContextAccessor
                .HttpContext?.User
                .FindFirstValue(
                    ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim)
                || !Guid.TryParse(
                    userIdClaim, out var userId))
            {
                _logger.LogError(
                    "UserID claim missing or invalid in JWT token. " +
                    "Cannot proceed with MRP operation without valid user identity.");
                throw new BusinessRuleException(
                    "User ID claim missing or invalid in JWT token. " +
                    "Cannot proceed with MRP operation without valid user identity.");
            }

            return userId;
        }
        private async Task<string> FetchComponentTypeAsync(Guid componentId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:ProductEndpoint"]
                    + $"/{componentId}";

                var response = await _gatewayHttpService
                    .GetAsync<ProductServiceResponse>(endpoint, token);

                return response?.Data?.ProductType ?? "Raw";
            }
            catch
            {
                return "Raw";
            }
        }

        // ============================================================
        // Auto-creates actual Work Orders in WorkExecution service
        // for all WO-type planned orders generated by MRP run.
        // Fire-and-forget — Planned Orders are already saved even if this fails.
        // ============================================================
        private async Task CreateWorkOrdersAsync(
            List<PlannedOrder> woOrders,
            DateTime requiredDate,
            Guid createdBy,
            string token)
        {
            var endpoint = _configuration["GatewaySettings:WorkOrderEndpoint"];

            foreach (var order in woOrders)
            {
                try
                {
                    var bomVersion     = await FetchActiveBOMVersionAsync(order.ProductID, token);
                    var routingVersion = await FetchActiveRoutingVersionAsync(order.ProductID, token);

                    var request = new WorkOrderExternalRequest
                    {
                        ProductID      = order.ProductID,
                        BOMVersion     = bomVersion,
                        RoutingVersion = routingVersion,
                        QtyPlanned     = order.Qty,
                        StartDate      = DateTime.UtcNow,
                        DueDate        = requiredDate,
                        CreatedBy      = createdBy
                    };

                    await MRPRetryWithBackoffAsync(async () =>
                    {
                        await _gatewayHttpService
                            .PostAsync<WorkOrderExternalRequest, object>(
                                endpoint, request, token);

                        _logger.LogInformation(
                            "Auto WO created — ProductID: {ProductID}, Qty: {Qty}",
                            order.ProductID, order.Qty);
                    }, $"AutoCreateWO-{order.ProductID}");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Auto WO creation failed for ProductID: {ProductID}. " +
                        "Planned Order is saved — create WO manually if needed.",
                        order.ProductID);
                    // Do NOT rethrow — other WOs should still be processed
                }
            }
        }

        // ============================================================
        // Fetches the active BOM version for a product.
        // Returns "1.0" if not found (safe default).
        // ============================================================
        private async Task<string> FetchActiveBOMVersionAsync(Guid productId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:BOMEndpoint"] + $"/{productId}";

                var response = await _gatewayHttpService
                    .GetAsync<BOMServiceResponse>(endpoint, token);

                var activeBOM = response?.Data?
                    .FirstOrDefault(b => b.Status == "Active")
                    ?? response?.Data?.FirstOrDefault();

                return activeBOM?.Version ?? "1.0";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Could not fetch BOM version for {ProductId} — defaulting to 1.0",
                    productId);
                return "1.0";
            }
        }

        // ============================================================
        // Fetches the active Routing version for a product.
        // Returns "1.0" if not found (safe default).
        // ============================================================
        private async Task<string> FetchActiveRoutingVersionAsync(Guid productId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:RoutingEndpoint"] + $"/{productId}";

                var response = await _gatewayHttpService
                    .GetAsync<RoutingServiceResponse>(endpoint, token);

                var activeRouting = response?.Data?
                    .FirstOrDefault(r => r.Status == "Active")
                    ?? response?.Data?.FirstOrDefault();

                return activeRouting?.Version ?? "1.0";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Could not fetch Routing version for {ProductId} — defaulting to 1.0",
                    productId);
                return "1.0";
            }
        }

        // ============================================================
        // Retry with exponential backoff — 3 attempts: 1s → 2s → 4s.
        // Used for cross-service calls from MRP.
        // ─── MRP Complete Notifications ──────────────────────────────────────────
        private async Task SendMRPCompleteNotificationsAsync(
            Guid              runId,
            List<PlannedOrder> orders,
            Guid              productId)
        {
            try
            {
                var token     = GetTokenFromContext();
                var poCount   = orders.Count(p => p.SuggestedType == SuggestedOrderType.PO);
                var woCount   = orders.Count(p => p.SuggestedType == SuggestedOrderType.WO);
                var shortRun  = runId.ToString().Replace("-", "").ToUpper()[..6];
                var shortProd = productId.ToString().Replace("-", "").ToUpper()[..6];

                // 1. Notify Planner — MRP run complete
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "Planner",
                        entityID   = runId.ToString(),
                        message    = $"MRP Run [{shortRun}] completed. " +
                                     $"{orders.Count} planned orders generated " +
                                     $"({poCount} Purchase Orders, {woCount} Work Orders). " +
                                     $"Please review and release as required.",
                        category   = "Planning",
                        severity   = "Info"
                    }, token);

                // 2. Notify Supervisor — orders need release
                if (orders.Count > 0)
                {
                    await _gatewayHttpService.PostAsync<object, object>(
                        "manuplan/notifications/role",
                        new {
                            targetRole = "Supervisor",
                            entityID   = runId.ToString(),
                            message    = $"MRP Run [{shortRun}] complete. " +
                                         $"{poCount} Purchase Orders and {woCount} Work Orders created for PROD-{shortProd}. " +
                                         $"Planner will release them — please be ready.",
                            category   = "Planning",
                            severity   = poCount > 0 ? "Warning" : "Info"
                        }, token);
                }

                // 3. Notify Admin — full summary
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "Admin",
                        entityID   = runId.ToString(),
                        message    = $"MRP Run [{shortRun}] completed — PROD-{shortProd}. " +
                                     $"Total: {orders.Count} orders (PO: {poCount}, WO: {woCount}).",
                        category   = "Planning",
                        severity   = "Info"
                    }, token);

                _logger.LogInformation(
                    "MRP completion notifications sent for Run {RunID}", runId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "MRP completion notifications failed for Run {RunID}. Main flow unaffected.", runId);
            }
        }

        // ============================================================
        private async Task MRPRetryWithBackoffAsync(Func<Task> action, string operationName)
        {
            var delays = new[] { 1000, 2000, 4000 };

            for (int attempt = 0; attempt <= delays.Length; attempt++)
            {
                try
                {
                    await action();
                    return;
                }
                catch (Exception ex)
                {
                    if (attempt == delays.Length)
                    {
                        _logger.LogError(ex,
                            "{Operation} failed after {Attempts} attempts.",
                            operationName, attempt + 1);
                        throw;
                    }

                    _logger.LogWarning(
                        "{Operation} attempt {Attempt} failed — retrying in {Delay}ms",
                        operationName, attempt + 1, delays[attempt]);

                    await Task.Delay(delays[attempt]);
                }
            }
        }
    }
}
