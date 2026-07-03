using System.Security.Claims;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.DTOs.External;
using ManuPlan.WorkExecution.Enums;
using ManuPlan.WorkExecution.Helpers;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Repositories.Interfaces;
using ManuPlan.WorkExecution.Services.Clients;
using ManuPlan.WorkExecution.Services.Interfaces;
using Microsoft.Data.SqlClient;

namespace ManuPlan.WorkExecution.Services.Implementations
{
    public class WorkOrderService : IWorkOrderService
    {
        private readonly IWorkOrderRepository
            _workOrderRepository;
        private readonly IGatewayHttpService
            _gatewayHttpService;
        private readonly IHttpContextAccessor
            _httpContextAccessor;
        private readonly IConfiguration
            _configuration;
        private readonly ILogger<WorkOrderService>
            _logger;
        private readonly IAuditService _audit;

        public WorkOrderService(
            IWorkOrderRepository workOrderRepository,
            IGatewayHttpService gatewayHttpService,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            ILogger<WorkOrderService> logger,
            IAuditService audit)
        {
            _workOrderRepository = workOrderRepository;
            _gatewayHttpService = gatewayHttpService;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _logger = logger;
            _audit = audit;
        }

        // ─────────────────────────────
        // GET ALL WORK ORDERS
        // ─────────────────────────────
        public async Task<IEnumerable<WorkOrderResponseDTO>> GetAllAsync()
        {
            try
            {
                var orders = await
                    _workOrderRepository
                        .GetAllAsync();

                return orders.Select(w => MapToResponseDTO(w));
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // GET WORK ORDERS BY ASSIGNED OPERATOR
        // ─────────────────────────────
        public async Task<IEnumerable<WorkOrderResponseDTO>> GetByAssignedOperatorAsync(Guid operatorId)
        {
            try
            {
                var allOrders = await
                    _workOrderRepository
                        .GetAllAsync();

                var filtered = allOrders.Where(wo =>
                    wo.Operations != null &&
                    wo.Operations.Any(op => op.AssignedToFK == operatorId)
                ).ToList();

                return filtered.Select(w => MapToResponseDTO(w));
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // GET WORK ORDER BY ID
        // ─────────────────────────────
        public async Task<WorkOrderResponseDTO>
            GetByIdAsync(Guid id)
        {
            try
            {
                var workOrder = await
                    _workOrderRepository
                        .GetByIdAsync(id);

                if (workOrder == null) return null;

                return MapToResponseDTO(workOrder);
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // CREATE WORK ORDER
        // ─────────────────────────────
        public async Task<WorkOrderResponseDTO>
            CreateAsync(WorkOrderRequestDTO dto)
        {
            try
            {
                var token = GetTokenFromContext();

                await ValidateProductAsync(dto.ProductID.Value, token);

                if (dto.DueDate <= dto.StartDate)
                    throw new BusinessRuleException(
                        "The due date must be later than the start date.");

                if (dto.QtyPlanned <= 0)
                    throw new BusinessRuleException(
                        "Planned quantity must be greater than zero.");

                if (dto.StartDate.Value.Date < DateTime.UtcNow.Date)
                    throw new BusinessRuleException(
                        "The start date cannot be in the past.");

                var createdBy = GetUserIdFromToken();

                var workOrder = new WorkOrder
                {
                    ProductID = dto.ProductID.Value,
                    BOMVersion = dto.BOMVersion,
                    RoutingVersion = dto.RoutingVersion,
                    QtyPlanned = dto.QtyPlanned.Value,
                    QtyCompleted = 0,
                    StartDate = dto.StartDate.Value,
                    DueDate = dto.DueDate.Value,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow,
                    Status = WorkOrderStatus.Draft
                };

                var created = await
                    _workOrderRepository
                        .CreateAsync(workOrder);

                _audit.Log(
                    AuditService.Actions.Created,
                    AuditService.Resources.WorkOrder,
                    created.WOID.ToString(),
                    new { created.ProductID, created.QtyPlanned, created.StartDate, created.DueDate, status = "Draft" });
                _ = SendWOCreatedNotificationAsync(created, token);

                return MapToResponseDTO(created);
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // UPDATE WORK ORDER
        // ─────────────────────────────
        public async Task<WorkOrderResponseDTO>
            UpdateAsync(Guid id, UpdateWorkOrderDTO dto)
        {
            try
            {
                var workOrder = await
                    _workOrderRepository
                        .GetByIdAsync(id);

                if (workOrder == null) return null;

                if (workOrder.Status != WorkOrderStatus.Draft)
                    throw new BusinessRuleException(
                        "Only work orders in Draft status can be updated.");

                if (dto.DueDate <= dto.StartDate)
                    throw new BusinessRuleException(
                        "The due date must be later than the start date.");

                workOrder.QtyPlanned = dto.QtyPlanned.Value;
                workOrder.StartDate = dto.StartDate.Value;
                workOrder.DueDate = dto.DueDate.Value;
                workOrder.BOMVersion = dto.BOMVersion;
                workOrder.RoutingVersion = dto.RoutingVersion;

                var updated = await
                    _workOrderRepository
                        .UpdateAsync(workOrder);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.WorkOrder,
                    id.ToString(),
                    new { workOrder.ProductID, workOrder.QtyPlanned, workOrder.StartDate, workOrder.DueDate });

                return MapToResponseDTO(updated);
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // UPDATE WORK ORDER STATUS
        // ─────────────────────────────
        public async Task<WorkOrderResponseDTO>
            UpdateStatusAsync(
                Guid id,
                UpdateWorkOrderStatusDTO dto)
        {
            try
            {
                var workOrder = await
                    _workOrderRepository
                        .GetByIdAsync(id);

                if (workOrder == null) return null;

                ValidateStatusTransition(
                    workOrder.Status, dto.Status.Value);

                if (dto.Status == WorkOrderStatus.Released)
                {
                    workOrder.ReleasedAt = DateTime.UtcNow;
                    _ = SendWOReleaseTaskAsync(workOrder);
                }

                if (dto.Status == WorkOrderStatus.InProgress)
                    workOrder.InProgressAt = DateTime.UtcNow;

                if (dto.Status == WorkOrderStatus.Completed)
                {
                    workOrder.CompletedAt = DateTime.UtcNow;
                    workOrder.QtyCompleted = workOrder.QtyPlanned;
                }

                if (dto.Status == WorkOrderStatus.Closed)
                    workOrder.ClosedAt = DateTime.UtcNow;

                var oldStatus = workOrder.Status;
                workOrder.Status = dto.Status.Value;

                var updated = await
                    _workOrderRepository
                        .UpdateAsync(workOrder);

                // ── WO Released/InProgress → Auto-deduct raw materials (BOM) ──
                if (dto.Status == WorkOrderStatus.InProgress)
                {
                    var token = GetTokenFromContext();
                    try
                    {
                        await ConsumeRawMaterialsAsync(updated, token);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Raw material consumption failed for WO {WOID}. " +
                            "User should manually verify inventory.",
                            updated.WOID);
                    }
                }
                // ─────────────────────────────────────────────────────────────

                // ── WO Complete → Inventory auto-add (FG/Component) + Quality auto-trigger ──
                if (dto.Status == WorkOrderStatus.Completed)
                {
                    var token = GetTokenFromContext();

                    // Fire-and-forget: notify Supervisor + Admin of completion
                    _ = SendWOCompletedNotificationAsync(updated, token);

                    try
                    {
                        await NotifyInventoryAsync(updated, token);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Inventory notification failed for WO {WOID}. " +
                            "Product {ProductID} may not be stored. Manual intervention required.",
                            updated.WOID, updated.ProductID);
                        _audit.Log(
                            AuditService.Actions.Updated,
                            AuditService.Resources.WorkOrder,
                            updated.WOID.ToString(),
                            new { error = "InventoryNotificationFailed", productID = updated.ProductID });
                    }

                    try
                    {
                        await NotifyQualityAsync(updated, token);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Quality inspection trigger failed for WO {WOID}. " +
                            "Inspector should create record manually.",
                            updated.WOID);
                    }
                }
                // ─────────────────────────────────────────────────────────────────────────

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.WorkOrder,
                    id.ToString(),
                    new { oldStatus = oldStatus.ToString(), newStatus = dto.Status.Value.ToString() });

                return MapToResponseDTO(updated);
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // DELETE WORK ORDER
        // ─────────────────────────────
        public async Task<bool> DeleteAsync(Guid id)
        {
            try
            {
                var workOrder = await
                    _workOrderRepository
                        .GetByIdAsync(id);

                if (workOrder == null) return false;

                if (workOrder.Status != WorkOrderStatus.Draft)
                    throw new BusinessRuleException(
                        "Only work orders in Draft status can be deleted.");

                _audit.Log(
                    AuditService.Actions.Deleted,
                    AuditService.Resources.WorkOrder,
                    id.ToString(),
                    new { workOrder.ProductID, status = workOrder.Status.ToString() });

                return await _workOrderRepository
                    .DeleteAsync(id);
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // Short display label — LAST 6 chars of the GUID (uppercase), matching the
        // frontend convention (slice(-6)) so notification/task text reads the same
        // as the Work Orders / Products tables.
        private static string Short(Guid id)
        {
            var clean = id.ToString().Replace("-", "").ToUpper();
            return clean.Substring(clean.Length - 6);
        }

        private static string GenerateLotBatch(WorkOrder workOrder)
        {
            var timestamp = workOrder.CompletedAt
                            ?? workOrder.InProgressAt
                            ?? workOrder.ReleasedAt
                            ?? DateTime.UtcNow;

            var datePart = timestamp.ToString("yyyyMMdd");
            var timePart = timestamp.ToString("HHmm");
            var idPart = workOrder.WOID.ToString().Substring(0, 8).ToUpper();

            return $"WO-{datePart}-{timePart}-{idPart}";
        }

        private async Task<bool> RetryWithBackoffAsync(
            Func<Task> action,
            string operationName,
            Guid contextId,
            int maxAttempts = 3)
        {
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    await action();
                    if (attempt > 1)
                    {
                        _logger.LogInformation(
                            "{Operation} succeeded on retry attempt {Attempt} for {ContextId}",
                            operationName, attempt, contextId);
                    }
                    return true;
                }
                catch (Exception ex) when (attempt < maxAttempts)
                {
                    var delayMs = (int)(Math.Pow(2, attempt - 1) * 1000);
                    _logger.LogWarning(ex,
                        "{Operation} failed on attempt {Attempt}/{Max} for {ContextId}. " +
                        "Retrying in {Delay}ms...",
                        operationName, attempt, maxAttempts, contextId, delayMs);
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "{Operation} FAILED after {Max} attempts for {ContextId}. " +
                        "Manual intervention required.",
                        operationName, maxAttempts, contextId);
                    return false;
                }
            }
            return false;
        }
        private async Task NotifyInventoryAsync(
            WorkOrder workOrder, string token)
        {
            var endpoint = _configuration[
                "GatewaySettings:InventoryWOEndpoint"];

            if (string.IsNullOrEmpty(endpoint))
            {
                _logger.LogWarning(
                    "InventoryWOEndpoint not configured — " +
                    "skipping inventory update for WO {WOID}",
                    workOrder.WOID);
                return;
            }

            var productType = await FetchProductTypeAsync(workOrder.ProductID, token);
            var userId = GetUserIdFromToken();

            var payload = new
            {
                woid = workOrder.WOID,
                productID = workOrder.ProductID,
                quantityProduced = workOrder.QtyCompleted > 0
                                   ? workOrder.QtyCompleted
                                   : workOrder.QtyPlanned,
                lotBatch = GenerateLotBatch(workOrder),
                productType = productType,
                performedByFK = userId
            };

            var success = await RetryWithBackoffAsync(
                async () => await _gatewayHttpService.PostAsync<object, object>(endpoint, payload, token),
                "Inventory WO-completion notification",
                workOrder.WOID);

            if (success)
            {
                _logger.LogInformation(
                    "✓ Inventory updated for WO {WOID} — Product {ProductID} (Type: {Type}), Qty {Qty}, Lot {LotBatch}",
                    workOrder.WOID, workOrder.ProductID, productType, payload.quantityProduced, payload.lotBatch);
            }
            else
            {
                _logger.LogError(
                    "✗ CRITICAL: Inventory notification FAILED after retries for WO {WOID} " +
                    "Product {ProductID} (Type: {Type}), Qty {Qty}. " +
                    "Product NOT stored in warehouse. Manual intervention required.",
                    workOrder.WOID, workOrder.ProductID, productType, payload.quantityProduced);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.WorkOrder,
                    workOrder.WOID.ToString(),
                    new
                    {
                        error = "InventoryNotificationFailed",
                        severity = "CRITICAL",
                        productID = workOrder.ProductID,
                        productType = productType,
                        qty = payload.quantityProduced,
                        lotBatch = payload.lotBatch,
                        action = "Product NOT stored. Manual inventory creation required."
                    });

                throw new InvalidOperationException(
                    $"Failed to store product {workOrder.ProductID} in inventory after retries. " +
                    $"WO {workOrder.WOID} requires manual inventory update.");
            }
        }

        
        private async Task NotifyQualityAsync(
            WorkOrder workOrder, string token)
        {
            var endpoint = _configuration[
                "GatewaySettings:QualityTriggerEndpoint"];

            if (string.IsNullOrEmpty(endpoint))
            {
                _logger.LogWarning(
                    "QualityTriggerEndpoint not configured — " +
                    "skipping quality inspection trigger for WO {WOID}",
                    workOrder.WOID);
                return;
            }

            var payload = new
            {
                woid = workOrder.WOID,
                productID = workOrder.ProductID,
                lotBatch = GenerateLotBatch(workOrder),
                quantityProduced = workOrder.QtyCompleted > 0
                                   ? workOrder.QtyCompleted
                                   : workOrder.QtyPlanned
            };

            var success = await RetryWithBackoffAsync(
                async () => await _gatewayHttpService.PostAsync<object, object>(endpoint, payload, token),
                "Quality inspection auto-trigger",
                workOrder.WOID);

            if (success)
            {
                _logger.LogInformation(
                    "Quality inspection auto-triggered for WO {WOID}, Product {ProductID}",
                    workOrder.WOID, workOrder.ProductID);
            }
            else
            {
                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.WorkOrder,
                    workOrder.WOID.ToString(),
                    new
                    {
                        warning = "QualityTriggerFailed",
                        productID = workOrder.ProductID,
                        action = "Inspector must create record manually"
                    });
            }
        }

        
        private async Task ConsumeRawMaterialsAsync(
            WorkOrder workOrder, string token)
        {
            try
            {
                var endpoint = _configuration[
                    "GatewaySettings:InventoryConsumeEndpoint"];

                if (string.IsNullOrEmpty(endpoint))
                {
                    _logger.LogWarning(
                        "InventoryConsumeEndpoint not configured — " +
                        "skipping raw material consumption for WO {WOID}",
                        workOrder.WOID);
                    return;
                }

                // Step 1: Fetch BOM for this product
                var bomLines = await FetchBOMLinesAsync(workOrder.ProductID, token);
                if (bomLines == null || bomLines.Count == 0)
                {
                    _logger.LogWarning(
                        "No active BOM found for product {ProductID}. " +
                        "Skipping raw material consumption for WO {WOID}.",
                        workOrder.ProductID, workOrder.WOID);
                    return;
                }

                // Step 2: Calculate consumption per line (BOM qty * WO qty * scrap factor)
                var consumeLines = new List<object>();
                foreach (var line in bomLines)
                {
                    var componentType = await FetchProductTypeAsync(line.ComponentID, token);
                    var totalQty = workOrder.QtyPlanned * line.QtyPer * (1m + line.ScrapFactor);

                    consumeLines.Add(new
                    {
                        componentID = line.ComponentID,
                        quantity = totalQty,
                        componentType = componentType   // "Raw" or "Component"
                    });
                }

                var userId = GetUserIdFromToken();

                var payload = new
                {
                    woid = workOrder.WOID,
                    productID = workOrder.ProductID,
                    performedByFK = userId,
                    bomLines = consumeLines
                };

                // Step 3: Call Inventory /wo-consume with retry
                var success = await RetryWithBackoffAsync(
                    async () => await _gatewayHttpService.PostAsync<object, object>(endpoint, payload, token),
                    "Inventory raw material consumption",
                    workOrder.WOID);

                if (success)
                {
                    _logger.LogInformation(
                        "Raw materials consumed for WO {WOID} — " +
                        "Product {ProductID}, {Count} BOM lines processed",
                        workOrder.WOID, workOrder.ProductID, consumeLines.Count);
                }
                else
                {
                    _audit.Log(
                        AuditService.Actions.Updated,
                        AuditService.Resources.WorkOrder,
                        workOrder.WOID.ToString(),
                        new
                        {
                            warning = "RawMaterialConsumptionFailed",
                            productID = workOrder.ProductID,
                            bomLineCount = consumeLines.Count,
                            action = "Material Manager must manually adjust stock"
                        });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to prepare raw material consumption for WO {WOID} — " +
                    "BOM fetch or processing error.",
                    workOrder.WOID);
            }
        }

       
        private async Task<string> FetchProductTypeAsync(Guid productId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:ProductEndpoint"]
                               + $"/{productId}";

                var response = await _gatewayHttpService
                    .GetAsync<ProductServiceResponse>(endpoint, token);

                var productType = response?.Data?.ProductType;
                if (string.IsNullOrEmpty(productType))
                {
                    _logger.LogWarning(
                        "ProductType is null/empty for Product {ProductID} — defaulting to 'Finished'. " +
                        "Inventory will be routed to FG Warehouse regardless of actual product type.",
                        productId);
                    return "Finished";
                }

                return productType;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to fetch ProductType for Product {ProductID} — defaulting to 'Finished'. " +
                    "Inventory will be routed to FG Warehouse regardless of actual product type.",
                    productId);
                return "Finished";
            }
        }

        private async Task<List<BOMLineExternalDto>?> FetchBOMLinesAsync(Guid productId, string token)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:BOMEndpoint"]
                               + $"/{productId}";

                var response = await _gatewayHttpService
                    .GetAsync<BOMServiceResponse>(endpoint, token);

                if (response?.Success != true || response.Data == null || response.Data.Count == 0)
                    return null;

                // Prefer Active BOM; fall back to first available
                var activeBom = response.Data.FirstOrDefault(b => b.Status == "Active")
                              ?? response.Data.First();

                return activeBom.Lines;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error fetching BOM lines for product {ProductID}", productId);
                return null;
            }
        }

  
        private void ValidateStatusTransition(
            WorkOrderStatus current,
            WorkOrderStatus requested)
        {
            var validTransitions = new Dictionary
                <WorkOrderStatus, List<WorkOrderStatus>>
            {
                { WorkOrderStatus.Draft,       new List<WorkOrderStatus> { WorkOrderStatus.Released,   WorkOrderStatus.Cancelled } },
                { WorkOrderStatus.Released,    new List<WorkOrderStatus> { WorkOrderStatus.InProgress, WorkOrderStatus.Cancelled } },
                { WorkOrderStatus.InProgress,  new List<WorkOrderStatus> { WorkOrderStatus.Completed } },
                { WorkOrderStatus.Completed,   new List<WorkOrderStatus> { WorkOrderStatus.Closed } },
                { WorkOrderStatus.Closed,      new List<WorkOrderStatus>() },
                { WorkOrderStatus.Cancelled,   new List<WorkOrderStatus>() }
            };

            if (current == requested)
                throw new BusinessRuleException(
                    $"The work order is already in '{current}' status.");

            if (!validTransitions[current].Contains(requested))
                throw new BusinessRuleException(
                    $"Invalid status transition from '{current}' to '{requested}'. " +
                    $"Allowed transitions: {string.Join(", ", validTransitions[current])}.");
        }

    
        private WorkOrderResponseDTO MapToResponseDTO(WorkOrder w)
        {
            return new WorkOrderResponseDTO
            {
                WOID = w.WOID,
                ProductID = w.ProductID,
                BOMVersion = w.BOMVersion,
                RoutingVersion = w.RoutingVersion,
                QtyPlanned = w.QtyPlanned,
                QtyCompleted = w.QtyCompleted,
                StartDate = w.StartDate,
                DueDate = w.DueDate,
                ReleasedAt = w.ReleasedAt,
                InProgressAt = w.InProgressAt,
                CompletedAt = w.CompletedAt,
                ClosedAt = w.ClosedAt,
                CreatedBy = w.CreatedBy,
                CreatedAt = w.CreatedAt,
                Status = w.Status.ToString(),
                Operations = w.Operations != null && w.Operations.Any()
                    ? w.Operations
                        .OrderBy(o => o.OpSeq)
                        .Select(o => new WorkOperationResponseDTO
                        {
                            OpID = o.OpID,
                            WOID = o.WOID,
                            OpSeq = o.OpSeq,
                            WorkCenterID = o.WorkCenterID,
                            AssignedToFK = o.AssignedToFK,
                            StartAt = o.StartAt,
                            EndAt = o.EndAt,
                            ActualTime = o.ActualTime,
                            OutputQty = o.OutputQty,
                            ScrapQty = o.ScrapQty,
                            Status = o.Status.ToString()
                        }).ToList()
                    : null
            };
        }

       
        private async Task ValidateProductAsync(Guid productId, string token)
        {
            try
            {
                var endpoint = _configuration[
                    "GatewaySettings:ProductEndpoint"] + $"/{productId}";

                _logger.LogInformation(
                    "Validating product {ProductId}", productId);

                var response = await _gatewayHttpService
                    .GetAsync<ProductServiceResponse>(endpoint, token);

                if (response?.Success != true || response.Data == null)
                    throw new BusinessRuleException(
                        "Product not found. Please " +
                        "ensure the product exists " +
                        "in Product & BOM module.");

                if (response.Data.Status != "Active")
                    throw new BusinessRuleException(
                        $"Product '{response.Data.Title}' " +
                        $"is not active. Only active " +
                        $"products can have work orders.");

                _logger.LogInformation(
                    "Product {ProductId} validated — {Title}",
                    productId, response.Data.Title);
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error validating product {ProductId}", productId);
                throw new ServiceUnavailableException(
                    "Unable to validate product. " +
                    "Please ensure Product & BOM " +
                    "service is running.");
            }
        }

        private string GetTokenFromContext()
        {
            var authHeader = _httpContextAccessor
                .HttpContext?.Request.Headers["Authorization"]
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
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userIdClaim)
                || !Guid.TryParse(userIdClaim, out var userId))
            {
                _logger.LogError(
                    "UserID claim missing or invalid in JWT token. " +
                    "Cannot proceed with WorkOrder operation without valid user identity.");
                throw new BusinessRuleException(
                    "User ID claim missing or invalid in JWT token. " +
                    "Cannot proceed with WorkOrder operation without valid user identity.");
            }

            return userId;
        }

        private async Task SendWOCreatedNotificationAsync(WorkOrder wo, string token)
        {
            try
            {
                var shortId   = Short(wo.WOID);
                var shortProd = Short(wo.ProductID);

                // Broadcast to ALL roles — new WO created (plant-wide visibility)
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/notifications/role",
                    new {
                        targetRole = "All",
                        entityID   = wo.WOID.ToString(),
                        message    = $"New Work Order [WO-{shortId}] created for PROD-{shortProd}. " +
                                     $"Qty planned: {wo.QtyPlanned} units. Status: Draft.",
                        category   = "WorkOrder",
                        severity   = "Info"
                    }, token);

                _logger.LogInformation(
                    "WO created notification broadcast to all roles for WO {WOID}", wo.WOID);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "WO created notification failed for WO {WOID}. Main flow unaffected.", wo.WOID);
            }
        }

        private async Task SendWOCompletedNotificationAsync(WorkOrder wo, string token)
        {
            try
            {
                var shortId   = Short(wo.WOID);
                var shortProd = Short(wo.ProductID);

                // NOTE: This runs fire-and-forget (the caller does `_ = SendWOCompleted…`),
                // so we must NOT use the request-scoped _gatewayHttpService — its HttpClient
                // gets disposed when the request scope ends, making the POST fail silently.
                // A self-contained HttpClient (like the Quality service uses) survives.
                var payload = new
                {
                    targetRole = "All",
                    entityID   = wo.WOID.ToString(),
                    message    = $"Work Order [WO-{shortId}] for PROD-{shortProd} " +
                                 $"has been COMPLETED. " +
                                 $"Qty produced: {wo.QtyCompleted} units. " +
                                 $"Product added to inventory.",
                    category   = "WorkOrder",
                    severity   = "Info"
                };

                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                await client.PostAsync("http://localhost:5000/manuplan/notifications/role", content);

                _logger.LogInformation(
                    "WO completion notification broadcast to all roles for WO {WOID}", wo.WOID);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "WO completion notification failed for WO {WOID}. Main flow unaffected.", wo.WOID);
            }
        }

        private async Task SendWOReleaseTaskAsync(WorkOrder wo)
        {
            try
            {
                var token   = GetTokenFromContext();
                var shortId = Short(wo.WOID);
                var payload = new
                {
                    targetRole   = "Operator",
                    assignedByID = Guid.Empty,
                    title        = $"Start work operations for WO-{shortId}",
                    description  = $"Work Order {wo.WOID} has been released. Begin production operations as per routing.",
                    entityID     = wo.WOID.ToString(),
                    entityType   = "WorkOrder",
                    priority     = "High",
                    category     = "Production",
                    dueDate      = (DateTime?)null
                };
                await _gatewayHttpService.PostAsync<object, object>(
                    "manuplan/tasks/role", payload, token);
                _logger.LogInformation(
                    "WO release task sent to Operators for WO {WOID}", wo.WOID);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "WO release task failed for WO {WOID}. Main flow unaffected.", wo.WOID);
            }
        }
    }
}