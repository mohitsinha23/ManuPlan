using System.Security.Claims;
using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.DTOs.External;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Repositories.Implementations;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using ManuPlan.MPSAndMRP.Services.Clients;
using ManuPlan.MPSAndMRP.Services.Interfaces;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Services.Implementations
{
    public class PlannedOrderService : IPlannedOrderService
    {

        private readonly IPlannedOrderRepository _plannedOrderRepository;
        private readonly IMPSRepository _mpsRepository;
        private readonly IGatewayHttpService _gatewayHttpService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PlannedOrderService> _logger;
        private readonly IAuditService _audit;

        public PlannedOrderService(IPlannedOrderRepository plannedOrderRepository, IMPSRepository mpsRepository, IGatewayHttpService gatewayHttpService, IHttpContextAccessor httpContextAccessor, IConfiguration configuration, ILogger<PlannedOrderService> logger, IAuditService audit)
        {
            _plannedOrderRepository = plannedOrderRepository;
            _mpsRepository = mpsRepository;
            _gatewayHttpService = gatewayHttpService;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _logger = logger;
            _audit = audit;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            try
            {
                
                var order = await _plannedOrderRepository.GetByIdAsync(id);

                if (order == null) return false;

                // Business Rule
                if (order.Status == PlannedOrderStatus.Completed)
                    throw new BusinessRuleException(
                        "Completed order can't get deleted!");

                _audit.Log(
                    AuditService.Actions.Deleted,
                    AuditService.Resources.PlannedOrder,
                    id.ToString(),
                    new { order.ProductID, status = order.Status.ToString(), suggestedType = order.SuggestedType.ToString() });

                return await _plannedOrderRepository.DeleteAsync(id);
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. Please try again!");
            }
        }

        public async Task<IEnumerable<PlannedOrderResponseDTO>> GetAllAsync()
        {
            try
            {
                var orders = await
                    _plannedOrderRepository
                        .GetAllAsync();

                return orders.Select(p =>
                    new PlannedOrderResponseDTO
                    {
                        PlanID = p.PlanID,
                        ProductID = p.ProductID,
                        Qty = p.Qty,
                        RequiredDate = p.RequiredDate,
                        SuggestedType = p.SuggestedType
                            .ToString(),
                        Priority = p.Priority,
                        Status = p.Status.ToString(),
                        RunID = p.RunID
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

        public async Task<PlannedOrderResponseDTO> GetByIdAsync(Guid id)
        {
            try
            {
                var order = await _plannedOrderRepository.GetByIdAsync(id);

                if (order == null) return null;

                return new PlannedOrderResponseDTO
                {
                    PlanID = order.PlanID,
                    ProductID = order.ProductID,
                    Qty = order.Qty,
                    RequiredDate = order.RequiredDate,
                    SuggestedType = order.SuggestedType.ToString(),
                    Priority = order.Priority,
                    Status = order.Status.ToString(),
                    RunID = order.RunID
                };
            }
            catch(Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. Please try again!");
            }
        }

        public async Task<IEnumerable<PlannedOrderResponseDTO>> GetByRunIdAsync(Guid runId)
        {
            try
            {
                var orders = await
                    _plannedOrderRepository
                        .GetByRunIdAsync(runId);

                return orders.Select(p =>
                    new PlannedOrderResponseDTO
                    {
                        PlanID = p.PlanID,
                        ProductID = p.ProductID,
                        Qty = p.Qty,
                        RequiredDate = p.RequiredDate,
                        SuggestedType = p.SuggestedType
                            .ToString(),
                        Priority = p.Priority,
                        Status = p.Status.ToString(),
                        RunID = p.RunID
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


        public async Task<PlannedOrderResponseDTO> UpdateStatusAsync(Guid id, UpdatePlannedOrderDTO dto)
        {
            try
            {
                var order = await _plannedOrderRepository.GetByIdAsync(id);

                if (order == null) return null;

                // Check Valid Transition
                ValidateStatusTransition(order.Status, dto.Status.Value);


                var oldStatus = order.Status;
                var oldPriority = order.Priority;
                order.Status = dto.Status.Value;
                order.Priority = dto.Priority;

                var updated = await _plannedOrderRepository.UpdateAsync(order);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.PlannedOrder,
                    id.ToString(),
                    new { order.ProductID, oldStatus = oldStatus.ToString(), newStatus = dto.Status.Value.ToString(), suggestedType = order.SuggestedType.ToString() });

                // ─── WO Auto-Create on Released (with rollback on failure) ─────
                if (dto.Status == PlannedOrderStatus.Released
                    && order.SuggestedType == SuggestedOrderType.WO)
                {
                    var woCreated = await CreateWorkOrderAsync(order);

                    if (woCreated)
                    {
                        // Fire-and-forget: notify Supervisor that WO was created
                        _ = SendWOCreatedNotificationAsync(order, id);
                    }

                    if (!woCreated)
                    {
                        // ── ROLLBACK ─────────────────────────────────────────
                        // Revert PlannedOrder to its previous status so the
                        // planner can retry. Prevents orphaned "Released" state
                        // where no actual WO exists.
                        _logger.LogError(
                            "WorkOrder creation failed for PlannedOrder {PlanID}. " +
                            "Rolling back status: {NewStatus} → {OldStatus}",
                            id, dto.Status.Value, oldStatus);

                        order.Status = oldStatus;
                        order.Priority = oldPriority;
                        await _plannedOrderRepository.UpdateAsync(order);

                        _audit.Log(
                            AuditService.Actions.Updated,
                            AuditService.Resources.PlannedOrder,
                            id.ToString(),
                            new
                            {
                                action = "Rollback",
                                reason = "WorkOrder creation failed",
                                rolledBackTo = oldStatus.ToString()
                            });

                        throw new BusinessRuleException(
                            $"WorkOrder creation failed for PlannedOrder {id}. " +
                            "Status reverted to '" + oldStatus + "'. " +
                            "Please verify BOM/Routing configuration and try again.");
                    }
                }
                // ───────────────────────────────────────────────────────────────

                // ─── Create Stock Alerts on PO Release ──────────────────────────
                if (dto.Status == PlannedOrderStatus.Released
                    && order.SuggestedType == SuggestedOrderType.PO)
                {
                    try
                    {
                        await CreateStockAlertsAsync(order);
                        _logger.LogInformation(
                            "Stock alerts created for PO {PlanID}",
                            id);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(
                            "Stock alert creation failed for PO {PlanID}: {Message}",
                            id, ex.Message);
                    }

                    // Fire-and-forget: notify Supervisors that a PO needs procurement
                    _ = SendPOReleaseNotificationAsync(order, id);

                    // Fire-and-forget: assign task to Material Handlers to arrange procurement
                    _ = SendPOReleaseTaskAsync(order, id);
                }
                // ───────────────────────────────────────────────────────────────

                return new PlannedOrderResponseDTO
                {
                    PlanID = updated.PlanID,
                    ProductID = updated.ProductID,
                    Qty = updated.Qty,
                    RequiredDate = updated.RequiredDate,
                    SuggestedType = updated.SuggestedType.ToString(),
                    Priority = updated.Priority,
                    Status = updated.Status.ToString(),
                    RunID = updated.RunID
                };
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch(Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "Database unavailable. Please try again!");
            }
        }


        private void ValidateStatusTransition(PlannedOrderStatus current, PlannedOrderStatus requested)
        {
            // These are valid transitions
            var validTransitions = new Dictionary
                <PlannedOrderStatus, List<PlannedOrderStatus>>
            {
                {
                    PlannedOrderStatus.Open,
                    new List<PlannedOrderStatus>
                    {
                        PlannedOrderStatus.Released,
                        PlannedOrderStatus.Cancelled
                    }
                },
                {
                    PlannedOrderStatus.Released,
                    new List<PlannedOrderStatus>
                    {
                        PlannedOrderStatus.Completed,
                        PlannedOrderStatus.Cancelled
                    }
                },
                {
                    PlannedOrderStatus.Completed,
                    new List<PlannedOrderStatus>()
                },
                {
                    PlannedOrderStatus.Cancelled,
                    new List<PlannedOrderStatus>()
                }
            };

            // Updating to same status is not allowed
            if (current == requested)
                throw new BusinessRuleException(
                    $"Order is already '{current}' ");

            // Check if transition is valid or not
            if (!validTransitions[current].Contains(requested))
                throw new BusinessRuleException(
                    $"Invalid status transition: " +
                    $"'{current}' to '{requested}' " +
                    $"Not allowed! " +
                    $"Valid options: " +
                    $"{string.Join(", ", validTransitions[current])}");
        }

        private async Task<string> FetchBOMVersionAsync(Guid productId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:BOMEndpoint"] + $"/{productId}";

                _logger.LogInformation(
                    "Fetching BOM version for " +
                    "product {ProductId}", productId);

                var response = await _gatewayHttpService
                    .GetAsync<BOMServiceResponse>(
                        endpoint, token);

                if (response?.Success != true
                    || response.Data == null
                    || !response.Data.Any())
                {
                    _logger.LogWarning(
                        "No BOM found for " +
                        "product {ProductId}", productId);
                    return null;
                }

                // Latest Active BOM version
                var latestBOM = response.Data
                    .FirstOrDefault(b =>
                        b.Status == "Active")
                    ?? response.Data
                        .OrderByDescending(b => b.Version)
                        .First();

                _logger.LogInformation(
                    "BOM version {Version} found " +
                    "for product {ProductId}",
                    latestBOM.Version, productId);

                return latestBOM.Version;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error fetching BOM version " +
                    "for product {ProductId}", productId);
                throw new ServiceUnavailableException(
                    "Unable to fetch BOM version. " +
                    "Please ensure Product & BOM " +
                    "service is running.");
            }
        }

        private async Task<string> FetchRoutingVersionAsync(Guid productId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:RoutingEndpoint"] + $"/{productId}";

                _logger.LogInformation(
                    "Fetching Routing version for " +
                    "product {ProductId}", productId);

                var response = await _gatewayHttpService
                    .GetAsync<RoutingServiceResponse>(
                        endpoint, token);

                if (response?.Success != true
                    || response.Data == null
                    || !response.Data.Any())
                {
                    _logger.LogWarning(
                        "No Routing found for " +
                        "product {ProductId}", productId);
                    return null;
                }

                // Latest Active Routing version
                var latestRouting = response.Data
                    .FirstOrDefault(r =>
                        r.Status == "Active")
                    ?? response.Data
                        .OrderByDescending(r => r.Version)
                        .First();

                _logger.LogInformation(
                    "Routing version {Version} found " +
                    "for product {ProductId}",
                    latestRouting.Version, productId);

                return latestRouting.Version;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error fetching Routing version " +
                    "for product {ProductId}", productId);
                throw new ServiceUnavailableException(
                    "Unable to fetch Routing version. " +
                    "Please ensure Product & BOM " +
                    "service is running.");
            }
        }

        private async Task<bool> CreateWorkOrderAsync(PlannedOrder order)
        {
            try
            {
                var token = GetTokenFromContext();
                var createdBy = GetUserIdFromToken();

                var endpoint = _configuration[
                    "GatewaySettings:WorkOrderEndpoint"];

                // BOM Version fetch
                var bomVersion = await
                    FetchBOMVersionAsync(
                        order.ProductID, token);

                if (string.IsNullOrEmpty(bomVersion))
                {
                    _logger.LogWarning(
                        "BOM version not found for " +
                        "product {ProductId} — " +
                        "WorkOrder creation failed!",
                        order.ProductID);
                    return false;
                }

                // Routing Version fetch
                var routingVersion = await
                    FetchRoutingVersionAsync(
                        order.ProductID, token);

                if (string.IsNullOrEmpty(routingVersion))
                {
                    _logger.LogWarning(
                        "Routing version not found for " +
                        "product {ProductId} — " +
                        "WorkOrder creation failed!",
                        order.ProductID);
                    return false;
                }

                // ── MPS StartDate DueDate fetch ──
                var startDate = DateTime.UtcNow;
                var dueDate = order.RequiredDate;

                try
                {
                    var mps = await _mpsRepository
                        .GetLatestByProductIdAsync(
                            order.ProductID);

                    if (mps != null)
                    {
                        // MPS mila! Dates use karo!
                        _logger.LogInformation(
                            "MPS found for ProductID " +
                            "{ProductId} — " +
                            "StartDate: {Start}, " +
                            "DueDate: {End}",
                            order.ProductID,
                            mps.PeriodStart,
                            mps.PeriodEnd);

                        startDate = mps.PeriodStart;

                        // DueDate — past mein hai?
                        // Fallback to RequiredDate!
                        dueDate = mps.PeriodEnd > DateTime.UtcNow
                            ? mps.PeriodEnd
                            : order.RequiredDate;
                    }
                    else
                    {
                        // MPS nahi mila — fallback!
                        _logger.LogWarning(
                            "No MPS found for " +
                            "ProductID {ProductId} — " +
                            "Using fallback dates!",
                            order.ProductID);
                    }
                }
                catch (Exception ex)
                {
                    // MPS fetch fail — fallback!
                    _logger.LogWarning(
                        ex,
                        "MPS fetch failed for " +
                        "ProductID {ProductId} — " +
                        "Using fallback dates!",
                        order.ProductID);
                }

                // Work Order request
                var workOrderRequest =
                    new WorkOrderExternalRequest
                    {
                        ProductID = order.ProductID,
                        BOMVersion = bomVersion,
                        RoutingVersion = routingVersion,
                        QtyPlanned = order.Qty,
                        StartDate = startDate,
                        DueDate = dueDate,
                        CreatedBy = createdBy
                    };

                _logger.LogInformation(
                    "Creating WorkOrder for " +
                    "PlannedOrder {PlanID} — " +
                    "BOM: {BOMVersion}, " +
                    "Routing: {RoutingVersion}",
                    order.PlanID,
                    bomVersion,
                    routingVersion);

                var response = await _gatewayHttpService
                    .PostAsync<
                        WorkOrderExternalRequest,
                        WorkOrderExternalResponse > (endpoint, workOrderRequest, token);

                if (response != null)
                {
                    _logger.LogInformation(
                        "WorkOrder {WOID} created " +
                        "successfully for " +
                        "PlannedOrder {PlanID}",
                        response.WOID,
                        order.PlanID);
                    return true;
                }

                _logger.LogWarning(
                    "WorkOrder creation returned null response " +
                    "for PlannedOrder {PlanID}!",
                    order.PlanID);
                return false;
            }
            catch (ServiceUnavailableException)
            {
                _logger.LogError(
                    "WorkOrder creation failed " +
                    "for PlannedOrder {PlanID} — " +
                    "BOM or Routing service unavailable!",
                    order.PlanID);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unexpected error creating " +
                    "WorkOrder for " +
                    "PlannedOrder {PlanID}",
                    order.PlanID);
                return false;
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
                    "Cannot proceed with PlannedOrder operation without valid user identity.");
                throw new BusinessRuleException(
                    "User ID claim missing or invalid in JWT token. " +
                    "Cannot proceed with PlannedOrder operation without valid user identity.");
            }

            return userId;
        }

        private async Task SendPOReleaseTaskAsync(PlannedOrder order, Guid planId)
        {
            try
            {
                var token   = GetTokenFromContext();
                var shortId = planId.ToString().Replace("-", "").ToUpper()[..6];
                var payload = new
                {
                    targetRole   = "Material",
                    assignedByID = Guid.Empty,
                    title        = $"Arrange procurement — {order.Qty} units for PO-{shortId}",
                    description  = $"Purchase Order {planId} has been released. Procure {order.Qty} units of product {order.ProductID}.",
                    entityID     = planId.ToString(),
                    entityType   = "PlannedOrder",
                    priority     = "High",
                    category     = "Procurement",
                    dueDate      = (DateTime?)order.RequiredDate
                };
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/tasks/role", payload, token);
                _logger.LogInformation(
                    "PO release task sent to Material Handlers for PO {PlanID}", planId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "PO release task failed for PO {PlanID}. Main flow unaffected.", planId);
            }
        }

        private async Task SendWOCreatedNotificationAsync(PlannedOrder order, Guid planId)
        {
            try
            {
                var token     = GetTokenFromContext();
                var shortId   = planId.ToString().Replace("-", "").ToUpper()[..6];
                var shortProd = order.ProductID.ToString().Replace("-", "").ToUpper()[..6];

                // Notify Supervisor — WO created, please set up operations
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "Supervisor",
                        entityID   = planId.ToString(),
                        message    = $"Work Order created from PO-{shortId} " +
                                     $"for PROD-{shortProd}. " +
                                     $"Qty: {order.Qty} units. " +
                                     $"Please create and assign operations to operators.",
                        category   = "WorkOrder",
                        severity   = "Info"
                    }, token);

                // Notify Admin
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "Admin",
                        entityID   = planId.ToString(),
                        message    = $"Work Order created from PO-{shortId} " +
                                     $"for PROD-{shortProd}, qty: {order.Qty}.",
                        category   = "WorkOrder",
                        severity   = "Info"
                    }, token);

                _logger.LogInformation(
                    "WO created notifications sent for PlannedOrder {PlanID}", planId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "WO created notification failed for PlanID {PlanID}. Main flow unaffected.", planId);
            }
        }

        private async Task SendPOReleaseNotificationAsync(PlannedOrder order, Guid planId)
        {
            try
            {
                var token     = GetTokenFromContext();
                var shortId   = planId.ToString().Replace("-", "").ToUpper()[..6];
                var shortProd = order.ProductID.ToString().Replace("-", "").ToUpper()[..6];

                // 1. Notify Supervisor — oversee procurement
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "Supervisor",
                        entityID   = planId.ToString(),
                        message    = $"Purchase Order [PO-{shortId}] for PROD-{shortProd} has been released. " +
                                     $"Qty required: {order.Qty} units. Please arrange procurement.",
                        category   = "Planning",
                        severity   = "Warning"
                    }, token);

                // 2. Notify Material — actual procurement handler
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "Material",
                        entityID   = planId.ToString(),
                        message    = $"Purchase Order [PO-{shortId}] for PROD-{shortProd} released. " +
                                     $"Procure {order.Qty} units and add to inventory.",
                        category   = "Inventory",
                        severity   = "Warning"
                    }, token);

                // 3. Notify Admin — full visibility
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "Admin",
                        entityID   = planId.ToString(),
                        message    = $"Purchase Order [PO-{shortId}] released for PROD-{shortProd}, " +
                                     $"qty: {order.Qty} units.",
                        category   = "Planning",
                        severity   = "Info"
                    }, token);

                _logger.LogInformation(
                    "PO release notifications sent (Supervisor, Material, Admin) for PO {PlanID}", planId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "PO release notification failed for PO {PlanID}. Main flow unaffected.", planId);
            }
        }

        private async Task CreateStockAlertsAsync(PlannedOrder order)
        {
            try
            {
                var token = GetTokenFromContext();

                // Step 1 — Inventory fetch karo
                // ProductID se sab locations lo!
                var inventoryEndpoint =
                    _configuration[
                        "GatewaySettings:InventoryEndpoint"]
                    + $"?productId={order.ProductID}";

                _logger.LogInformation(
                    "Fetching inventory locations " +
                    "for PO {PlanID} — " +
                    "ProductID: {ProductId}",
                    order.PlanID,
                    order.ProductID);

                var inventoryResponse = await
                    _gatewayHttpService
                        .GetAsync<InventoryServiceResponse>(
                            inventoryEndpoint, token);

                // Step 2 — Koi inventory nahi mila?
                // Log karo aur skip karo!
                if (inventoryResponse?.Data == null
                    || !inventoryResponse.Data.Any())
                {
                    _logger.LogWarning(
                        "No inventory locations found " +
                        "for ProductID {ProductId} — " +
                        "Skipping stock alert creation " +
                        "for PO {PlanID}",
                        order.ProductID,
                        order.PlanID);
                    return;
                }

                var stockAlertEndpoint =
                    _configuration[
                        "GatewaySettings:StockAlertEndpoint"];

                // Step 3 — Har location ke liye
                // ek alag alert banao!
                var locations = inventoryResponse.Data
                    .Select(i => i.LocationID)
                    .Distinct()
                    .ToList();

                _logger.LogInformation(
                    "Creating stock alerts for " +
                    "PO {PlanID} — " +
                    "{LocationCount} location(s) found",
                    order.PlanID,
                    locations.Count);

                foreach (var locationId in locations)
                {
                    try
                    {
                        // Current stock us location pe
                        var currentStock = inventoryResponse
                            .Data
                            .Where(i =>
                                i.LocationID == locationId)
                            .Sum(i => i.AvailableQty);

                        var alertRequest = new
                        {
                            productId = order.ProductID,
                            locationId = locationId,
                            // ← Dynamic! DB se aaya! ✅
                            lotBatch =
                                $"PO-{order.PlanID:N}",
                            alertType = "PORelease",
                            requiredQuantity = order.Qty,
                            currentStock = currentStock,
                            sourceReference =
                                $"PlannedOrder-{order.PlanID}",
                            poLineId = order.PlanID
                        };

                        await _gatewayHttpService
                            .PostAsync<object, object>(
                                stockAlertEndpoint,
                                alertRequest,
                                token);

                        _logger.LogInformation(
                            "Stock alert created for " +
                            "PO {PlanID} — " +
                            "LocationID: {LocationId}, " +
                            "CurrentStock: {CurrentStock}",
                            order.PlanID,
                            locationId,
                            currentStock);
                    }
                    catch (Exception ex)
                    {
                        // Ek location fail hone pe
                        // baaki locations try karte raho!
                        _logger.LogWarning(
                            ex,
                            "Failed to create stock alert " +
                            "for PO {PlanID} — " +
                            "LocationID: {LocationId}",
                            order.PlanID,
                            locationId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "CreateStockAlertsAsync failed " +
                    "for PO {PlanID}: {Message}",
                    order.PlanID,
                    ex.Message);
            }
        }
    }
}
