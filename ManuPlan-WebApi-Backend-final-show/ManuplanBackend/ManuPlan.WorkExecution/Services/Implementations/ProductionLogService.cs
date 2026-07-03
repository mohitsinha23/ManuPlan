using System.Text.Json;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Enums;
using ManuPlan.WorkExecution.Helpers;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Repositories.Interfaces;
using ManuPlan.WorkExecution.Services.Clients;
using ManuPlan.WorkExecution.Services.Interfaces;

namespace ManuPlan.WorkExecution.Services.Implementations
{
    public class ProductionLogService
        : IProductionLogService
    {
        private readonly IProductionLogRepository
            _logRepository;
        private readonly IWorkOrderRepository
            _workOrderRepository;
        private readonly IWorkOperationRepository
            _operationRepository;
        private readonly IAuditService _audit;

        public ProductionLogService(
            IProductionLogRepository logRepository,
            IWorkOrderRepository workOrderRepository,
            IWorkOperationRepository operationRepository,
            IAuditService audit)
        {
            _logRepository = logRepository;
            _workOrderRepository = workOrderRepository;
            _operationRepository = operationRepository;
            _audit = audit;
        }

        // ─────────────────────────────
        // GET ALL LOGS
        // ─────────────────────────────
        public async Task<IEnumerable<ProductionLogResponseDTO>> GetAllAsync()
        {
            try
            {
                var logs = await _logRepository.GetAllAsync();
                return logs.Select(l => MapToResponseDTO(l));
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
        // GET LOGS BY WORK ORDER
        // ─────────────────────────────
        public async Task<IEnumerable<ProductionLogResponseDTO>> GetByWorkOrderAsync(Guid woid)
        {
            try
            {
                var logs = await
                    _logRepository
                        .GetByWorkOrderAsync(woid);

                return logs.Select(l => MapToResponseDTO(l));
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
        // GET LOGS BY OPERATION
        // ─────────────────────────────
        public async Task<IEnumerable<ProductionLogResponseDTO>> GetByOperationAsync(Guid opId)
        {
            try
            {
                var logs = await
                    _logRepository
                        .GetByOperationAsync(
                            opId);

                return logs
                    .Select(l => MapToResponseDTO(l));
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
        // CREATE PRODUCTION LOG
        // ─────────────────────────────
        public async Task<ProductionLogResponseDTO>
            CreateAsync(ProductionLogRequestDTO dto)
        {
            try
            {
                // Business Rule 1 —
                // Verify work order exists
                var workOrder = await
                    _workOrderRepository
                        .GetByIdAsync(dto.WOID.Value);

                if (workOrder == null)
                    throw new BusinessRuleException(
                        "The specified work order does not exist.");

                // Business Rule 2 —
                // Logs cannot be added to closed or cancelled work orders
                if (workOrder.Status ==
                    WorkOrderStatus.Closed ||
                    workOrder.Status ==
                    WorkOrderStatus.Cancelled)
                    throw new BusinessRuleException(
                        $"Production logs cannot be added to a work order " +
                        $"with status '{workOrder.Status}'.");

                // Business Rule 3 —
                // Verify operation exists
                var operation = await
                    _operationRepository
                        .GetByIdAsync(dto.OpID.Value);

                if (operation == null)
                    throw new BusinessRuleException(
                        "The specified work operation does not exist.");

                // Business Rule 4 —
                // Operation must belong to the given work order
                if (operation.WOID != dto.WOID)
                    throw new BusinessRuleException(
                        "The specified operation does not belong " +
                        "to the given work order.");

                var log = new ProductionLog
                {
                    WOID = dto.WOID.Value,
                    OpID = dto.OpID.Value,
                    Timestamp = DateTime.UtcNow,
                    EventType = dto.EventType.Value,
                    DetailsJSON = dto.DetailsJSON,
                    PerformedByFK = dto.PerformedByFK.Value
                };

                var created = await
                    _logRepository.CreateAsync(log);

                _audit.Log(
                    AuditService.Actions.Created,
                    AuditService.Resources.ProductionLog,
                    created.LogID.ToString(),
                    new { created.WOID, created.OpID, eventType = created.EventType.ToString(), created.PerformedByFK });

                return MapToResponseDTO(created);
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

        // ─────────────────────────────
        // PRIVATE — Map to DTO
        // ─────────────────────────────
        private ProductionLogResponseDTO MapToResponseDTO(
            ProductionLog l)
        {
            return new ProductionLogResponseDTO
            {
                LogID = l.LogID,
                WOID = l.WOID,
                OpID = l.OpID,
                Timestamp = l.Timestamp,
                EventType = l.EventType.ToString(),
                Details = ParseJson(l.DetailsJSON),
                PerformedByFK = l.PerformedByFK
            };
        }

        // ─────────────────────────────
        // PRIVATE — Parse JSON
        // ─────────────────────────────
        private object ParseJson(string jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;

            try
            {
                return JsonSerializer.Deserialize<object>(
                    jsonString,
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
    }
}