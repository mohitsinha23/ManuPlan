using System.Security.Claims;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.DTOs.External;
using ManuPlan.WorkExecution.Enums;
using ManuPlan.WorkExecution.Helpers;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Repositories.Interfaces;
using ManuPlan.WorkExecution.Services.Clients;
using ManuPlan.WorkExecution.Services.Interfaces;

namespace ManuPlan.WorkExecution.Services.Implementations
{
    public class WorkOperationService
        : IWorkOperationService
    {
        private readonly IWorkOperationRepository
            _operationRepository;
        private readonly IWorkOrderRepository
            _workOrderRepository;
        private readonly IGatewayHttpService
        _gatewayHttpService;
        private readonly IHttpContextAccessor
            _httpContextAccessor;
        private readonly IConfiguration
            _configuration;
        private readonly ILogger<WorkOperationService>
            _logger;
        private readonly IAuditService _audit;

        public WorkOperationService(
            IWorkOperationRepository operationRepository,
            IWorkOrderRepository workOrderRepository,
            IGatewayHttpService gatewayHttpService,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            ILogger<WorkOperationService> logger,
            IAuditService audit)
        {
            _operationRepository = operationRepository;
            _workOrderRepository = workOrderRepository;
            _gatewayHttpService = gatewayHttpService;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _logger = logger;
            _audit = audit;
        }

        // ─────────────────────────────
        // GET OPERATIONS BY WORK ORDER
        // ─────────────────────────────
        public async Task<IEnumerable<WorkOperationResponseDTO>> GetByWorkOrderAsync(Guid woid)
        {
            try
            {
                var operations = await
                    _operationRepository
                        .GetByWorkOrderAsync(woid);

                return operations.Select(o => MapToResponseDTO(o));
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // GET OPERATIONS BY ASSIGNED OPERATOR
        // ─────────────────────────────
        public async Task<IEnumerable<WorkOperationResponseDTO>> GetByAssignedOperatorAsync(Guid operatorId)
        {
            try
            {
                var operations = await
                    _operationRepository
                        .GetByAssignedOperatorAsync(operatorId);

                return operations.Select(o => MapToResponseDTO(o));
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // GET OPERATION BY ID
        // ─────────────────────────────
        public async Task<WorkOperationResponseDTO>
            GetByIdAsync(Guid id)
        {
            try
            {
                var operation = await
                    _operationRepository
                        .GetByIdAsync(id);

                if (operation == null) return null;

                return MapToResponseDTO(operation);
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // CREATE OPERATION
        // ─────────────────────────────
        public async Task<WorkOperationResponseDTO>
            CreateAsync(WorkOperationRequestDTO dto)
        {
            try
            {
                var token = GetTokenFromContext();
                // Business Rule 1 —
                // Verify work order exists
                var workOrder = await
                    _workOrderRepository
                        .GetByIdAsync(dto.WOID.Value);

                if (workOrder == null)
                    throw new BusinessRuleException(
                        "The specified work order does not exist.");

                // Business Rule 2 —
                // Work order must be released
                if (workOrder.Status ==
                    WorkOrderStatus.Draft)
                    throw new BusinessRuleException(
                        "Operations cannot be created while the work order is in Draft status. " +
                        "Please release the work order first.");

                // Business Rule 3 —
                // No operations in cancelled or closed work orders
                if (workOrder.Status ==
                    WorkOrderStatus.Cancelled ||
                    workOrder.Status ==
                    WorkOrderStatus.Closed)
                    throw new BusinessRuleException(
                        $"Operations cannot be created for a work order with status '{workOrder.Status}'.");

                // Business Rule 4 —
                // Duplicate operation sequence check
                var isDuplicate = await
                    _operationRepository
                        .IsDuplicateOpSeqAsync(
                            dto.WOID.Value, dto.OpSeq.Value);

                if (isDuplicate)
                    throw new DuplicateEntryException(
                        $"Operation sequence '{dto.OpSeq}' already exists for the specified work order.");

                // Business Rule 5 —
                // Operation sequence must be positive
                if (dto.OpSeq <= 0)
                    throw new BusinessRuleException(
                        "Operation sequence must be greater than zero.");

                // Business Rule 6 —
                // WorkCenter validate
                var workCenter = await ValidateWorkCenterAsync(dto.WorkCenterID.Value, token);

                // Business Rule —
                // PlannedEndAt > PlannedStartAt
                if (dto.PlannedEndAt <= dto.PlannedStartAt)
                    throw new BusinessRuleException(
                        "Planned end time must be " +
                        "after planned start time.");

                // Business Rule 7 —
                // AllocatedHours cannot exceed WorkCenter capacity
                if (dto.AllocatedHours.Value > workCenter.CapacityUnits)
                    throw new BusinessRuleException(
                        $"Allocated hours ({dto.AllocatedHours}) cannot " +
                        $"exceed the work center's capacity " +
                        $"({workCenter.CapacityUnits} hours).");

                // Business Rule 8 —
                // Operation must be assigned to an operator
                if (!dto.AssignedToFK.HasValue || dto.AssignedToFK == Guid.Empty)
                    throw new BusinessRuleException(
                        "Operation must be assigned to an operator. " +
                        "Please select an operator from the Assigned To field.");

                // Business Rule —
                // PlannedStartAt past mein nahi
                if (dto.PlannedStartAt.Value
                    < DateTime.UtcNow.AddMinutes(-5))
                    throw new BusinessRuleException(
                        "Planned start time cannot " +
                        "be in the past.");

                var operation = new WorkOperation
                {
                    WOID = dto.WOID.Value,
                    OpSeq = dto.OpSeq.Value,
                    WorkCenterID = dto.WorkCenterID.Value,
                    AssignedToFK = dto.AssignedToFK,
                    Status = OperationStatus.Pending
                };

                var created = await
                    _operationRepository
                        .CreateAsync(operation);

                var allocationSuccess = await CreateResourceAllocationAsync(created, workOrder, workCenter, token, dto.PlannedStartAt.Value, dto.PlannedEndAt.Value, dto.AllocatedHours.Value);

                if (!allocationSuccess)
                {
                    await _operationRepository
                        .DeleteAsync(created.OpID);

                    throw new ConflictException(
                        $"Work center '{workCenter.Name}' is already allocated for the requested time slot " +
                        $"({dto.PlannedStartAt.Value:yyyy-MM-dd HH:mm} to {dto.PlannedEndAt.Value:yyyy-MM-dd HH:mm}). " +
                        $"Please choose a different time slot.");
                }

                _audit.Log(
                    AuditService.Actions.Created,
                    AuditService.Resources.WorkOperation,
                    created.OpID.ToString(),
                    new { created.WOID, created.OpSeq, created.WorkCenterID, status = "Pending" });

                return MapToResponseDTO(created);
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (DuplicateEntryException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // UPDATE OPERATION STATUS
        // ─────────────────────────────
        public async Task<WorkOperationResponseDTO>
            UpdateStatusAsync(
                Guid id,
                UpdateWorkOperationStatusDTO dto)
        {
            try
            {
                var operation = await
                    _operationRepository
                        .GetByIdAsync(id);

                if (operation == null) return null;

                // Business Rule 1 —
                // Valid Status Transition
                ValidateStatusTransition(
                    operation.Status, dto.Status.Value);

                // Business Rule 2 —
                // Scrap quantity cannot exceed output quantity
                if (dto.ScrapQty > dto.OutputQty
                    && dto.OutputQty > 0)
                    throw new BusinessRuleException(
                        "Scrap quantity cannot be greater than output quantity.");

                // Update timestamps and quantities based on status
                if (dto.Status ==
                    OperationStatus.InProgress)
                    operation.StartAt = DateTime.UtcNow;

                if (dto.Status ==
                    OperationStatus.Completed)
                {
                    operation.EndAt = DateTime.UtcNow;
                    operation.OutputQty = dto.OutputQty;
                    operation.ScrapQty = dto.ScrapQty;
                    operation.ActualTime = dto.ActualTime;
                }

                var oldStatus = operation.Status;
                operation.Status = dto.Status.Value;

                var updated = await
                    _operationRepository
                        .UpdateAsync(operation);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.WorkOperation,
                    id.ToString(),
                    new { operation.WOID, oldStatus = oldStatus.ToString(), newStatus = dto.Status.Value.ToString() });

                return MapToResponseDTO(updated);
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
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        public async Task HoldByWorkCenterAsync(Guid workCenterId)
        {
            try
            {
                await _operationRepository.HoldAllInProgressByWorkCenterAsync(workCenterId);
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient.SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The database service is currently unavailable. " +
                    "Please try again later.");
            }
        }

        // ─────────────────────────────
        // PRIVATE — Status Transition
        // ─────────────────────────────
        private void ValidateStatusTransition(
            OperationStatus current,
            OperationStatus requested)
        {
            var validTransitions = new Dictionary
                <OperationStatus,
                 List<OperationStatus>>
            {
                {
                    OperationStatus.Pending,
                    new List<OperationStatus>
                    {
                        OperationStatus.InProgress,
                        OperationStatus.OnHold
                    }
                },
                {
                    OperationStatus.InProgress,
                    new List<OperationStatus>
                    {
                        OperationStatus.Completed,
                        OperationStatus.OnHold
                    }
                },
                {
                    OperationStatus.OnHold,
                    new List<OperationStatus>
                    {
                        OperationStatus.InProgress
                    }
                },
                {
                    OperationStatus.Completed,
                    new List<OperationStatus>()
                }
            };

            if (current == requested)
                throw new BusinessRuleException(
                    $"The operation is already in '{current}' status.");

            if (!validTransitions[current]
                .Contains(requested))

                throw new BusinessRuleException(
                                    $"Invalid status transition from '{current}' to '{requested}'. " +
                                    $"Allowed transitions: {string.Join(", ", validTransitions[current])}.");

        }

        // ─────────────────────────────
        // PRIVATE — Map to DTO
        // ─────────────────────────────
        private WorkOperationResponseDTO MapToResponseDTO(
            WorkOperation o)
        {
            return new WorkOperationResponseDTO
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
            };
        }

        private async Task<WorkCenterExternalDto> ValidateWorkCenterAsync(Guid workCenterId, string token)
        {
            try
            {
                var endpoint =
                    _configuration[
                        "GatewaySettings:" +
                        "WorkCenterEndpoint"]
                    + $"/{workCenterId}";

                _logger.LogInformation(
                    "Validating WorkCenter {Id}",
                    workCenterId);

                var response = await _gatewayHttpService
                    .GetAsync<WorkCenterExternalDto>(
                        endpoint, token);

                if (response == null)
                    throw new BusinessRuleException(
                        "The specified work center " +
                        "does not exist. Please ensure " +
                        "it is configured in Capacity " +
                        "Planning module.");

                if (response.Status != "Active")
                    throw new BusinessRuleException(
                        $"Work center '{response.Name}' " +
                        $"is not active and cannot " +
                        $"be assigned to an operation.");

                _logger.LogInformation(
                    "WorkCenter {Id} validated — " +
                    "{Name}, Capacity: {Capacity}h",
                    workCenterId,
                    response.Name,
                    response.CapacityUnits);

                return response;
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error validating WorkCenter {Id}",
                    workCenterId);
                throw new ServiceUnavailableException(
                    "Unable to validate work center. " +
                    "Please ensure Capacity Planning " +
                    "service is running.");
            }
        }

        private async Task<bool> CreateResourceAllocationAsync(WorkOperation operation, WorkOrder workOrder, WorkCenterExternalDto workCenter, string token, DateTime plannedStartAt, DateTime plannedEndAt, decimal allocatedHours)
        {
            try
            {
                var endpoint = _configuration["GatewaySettings:" + "ResourceAllocationEndpoint"];


                var allocationRequest =
                    new ResourceAllocationExternalRequest
                    {
                        WorkCenterID = operation.WorkCenterID,
                        WOID = operation.WOID,
                        OpID = operation.OpID,
                        StartAt = plannedStartAt,
                        EndAt = plannedEndAt,
                        AllocatedHours = allocatedHours
                    };

                _logger.LogInformation(
                    "Creating ResourceAllocation " +
                    "for Operation {OpId} — " +
                    "WorkCenter: {WCName}, " +
                    "StartAt: {StartAt}, " +
                    "EndAt: {EndAt}, " +
                    "Hours: {Hours}",
                    operation.OpID,
                    workCenter.Name,
                    plannedStartAt,
                    plannedEndAt,
                    workCenter.CapacityUnits);

                var response = await _gatewayHttpService
                    .PostAsync<
                        ResourceAllocationExternalRequest,
                        ResourceAllocationExternalResponse > (endpoint, allocationRequest, token);

                if (response != null)
                {
                    _logger.LogInformation(
                        "ResourceAllocation {AllocId} " +
                        "created successfully for " +
                        "Operation {OpId}",
                        response.AllocID,
                        operation.OpID);
                    return true;
                }
                else
                {
                    _logger.LogWarning(
                        "ResourceAllocation creation " +
                        "failed for Operation {OpId}! " +
                        operation.OpID);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to create " +
                    "ResourceAllocation for " +
                    "Operation {OpId}",
                    operation.OpID);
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
    }
}