using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Enums;
using ManuPlan.CapacityPlanning.Helpers;
using ManuPlan.CapacityPlanning.Models;
using ManuPlan.CapacityPlanning.Repositories
    .Interfaces;
using ManuPlan.CapacityPlanning.Services.Clients;
using ManuPlan.CapacityPlanning.Services.Interfaces;

namespace ManuPlan.CapacityPlanning.Services
    .Implementations
{
    public class ResourceAllocationService
        : IResourceAllocationService
    {
        private readonly IResourceAllocationRepository
            _allocationRepository;
        private readonly IWorkCenterRepository
            _workCenterRepository;
        private readonly IWorkExecutionClient
            _workExecutionClient;
        private readonly IAuditService _audit;

        public ResourceAllocationService(
            IResourceAllocationRepository
                allocationRepository,
            IWorkCenterRepository workCenterRepository,
            IWorkExecutionClient workExecutionClient,
            IAuditService audit)
        {
            _allocationRepository = allocationRepository;
            _workCenterRepository = workCenterRepository;
            _workExecutionClient = workExecutionClient;
            _audit = audit;
        }

        // ─────────────────────────────
        // GET BY WORKCENTER
        // ─────────────────────────────
        public async Task<IEnumerable<ResourceAllocationResponseDTO>> GetByWorkCenterAsync(Guid workCenterId)
        {
            try
            {
                var allocations = await
                    _allocationRepository
                        .GetByWorkCenterAsync(
                            workCenterId);

                return allocations.Select(a => MapToResponseDTO(a));
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The service is temporarily " +
                    "unavailable. Please try " +
                    "again later.");
            }
        }

        // ─────────────────────────────
        // GET BY ID
        // ─────────────────────────────
        public async Task<ResourceAllocationResponseDTO>
            GetByIdAsync(Guid id)
        {
            try
            {
                var allocation = await
                    _allocationRepository
                        .GetByIdAsync(id);

                if (allocation == null)
                    throw new NotFoundException(
                        $"Resource allocation with " +
                        $"ID '{id}' was not found.");

                return MapToResponseDTO(allocation);
            }
            catch (NotFoundException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The service is temporarily " +
                    "unavailable. Please try " +
                    "again later.");
            }
        }

        // ─────────────────────────────
        // CREATE — Conflict Check!
        // ─────────────────────────────
        public async Task<ResourceAllocationResponseDTO>
            CreateAsync(ResourceAllocationRequestDTO dto)
        {
            try
            {
                // Rule 1 — WorkCenter exist karta hai?
                var workCenter = await
                    _workCenterRepository
                        .GetByIdAsync(
                            dto.WorkCenterID.Value);

                if (workCenter == null)
                    throw new NotFoundException(
                        $"Work center with ID " +
                        $"'{dto.WorkCenterID}' " +
                        $"was not found.");

                // Rule 2 — WorkCenter Active hona chahiye
                if (workCenter.Status !=
                    WorkCenterStatus.Active)
                    throw new BusinessRuleException(
                        $"Work center " +
                        $"'{workCenter.Name}' is not " +
                        $"active and cannot be " +
                        $"allocated.");

                // Rule 3 — WOID exists in WorkExecution?
                var woExists = await
                    _workExecutionClient
                        .WorkOrderExistsAsync(
                            dto.WOID.Value);

                if (!woExists)
                    throw new NotFoundException(
                        $"Work order with ID " +
                        $"'{dto.WOID}' was not found.");

                // Rule 4 — OpID exists in WorkExecution?
                var opExists = await
                    _workExecutionClient
                        .WorkOperationExistsAsync(
                            dto.OpID.Value);

                if (!opExists)
                    throw new NotFoundException(
                        $"Operation with ID " +
                        $"'{dto.OpID}' was not found.");

                // Rule 5 — EndAt > StartAt
                if (dto.EndAt <= dto.StartAt)
                    throw new BusinessRuleException(
                        "The end time must be after " +
                        "the start time.");

                // Rule 6 — StartAt past mein nahi
                if (dto.StartAt.Value < DateTime.UtcNow.AddMinutes(-5))
                    throw new BusinessRuleException(
                        "The start time cannot be " +
                        "in the past.");

                // Rule 7 — AllocatedHours capacity
                // se zyada nahi ho sakti!
                if (dto.AllocatedHours >
                    workCenter.CapacityUnits)
                    throw new BusinessRuleException(
                        $"Allocated hours " +
                        $"({dto.AllocatedHours}) " +
                        $"cannot exceed the work " +
                        $"center capacity " +
                        $"({workCenter.CapacityUnits}" +
                        $" hours).");

                // Rule 8 — CONFLICT CHECK!
                // Sabse important rule!
                var hasConflict = await
                    _allocationRepository
                        .HasConflictAsync(
                            dto.WorkCenterID.Value,
                            dto.StartAt.Value,
                            dto.EndAt.Value);

                if (hasConflict)
                    throw new ConflictException(
                        $"Work center '{workCenter.Name}' is already allocated for the requested time slot " +
                        $"({dto.StartAt:yyyy-MM-dd HH:mm} to {dto.EndAt:yyyy-MM-dd HH:mm}). " +
                        $"Please choose a different time slot.");

                var allocation = new ResourceAllocation
                {
                    WorkCenterID = dto.WorkCenterID
                        .Value,
                    WOID = dto.WOID.Value,
                    OpID = dto.OpID.Value,
                    StartAt = dto.StartAt.Value,
                    EndAt = dto.EndAt.Value,
                    AllocatedHours = dto.AllocatedHours
                        .Value,
                    Status = AllocationStatus.Planned,
                    CreatedAt = DateTime.UtcNow
                };

                var created = await
                    _allocationRepository
                        .CreateAsync(allocation);

                _audit.Log(
                    AuditService.Actions.Created,
                    AuditService.Resources.ResourceAllocation,
                    created.AllocID.ToString(),
                    new { created.WorkCenterID, created.WOID, created.StartAt, created.EndAt, created.AllocatedHours, status = "Planned" });

                // WorkCenter naam ke saath return karo
                created.WorkCenter = workCenter;

                return MapToResponseDTO(created);
            }
            catch (NotFoundException)
            {
                throw;
            }
            catch (BusinessRuleException)
            {
                throw;
            }
            catch (ConflictException)
            {
                throw;
            }
            catch (Exception ex) when (
                ex is Microsoft.Data.SqlClient
                    .SqlException ||
                ex is TimeoutException)
            {
                throw new ServiceUnavailableException(
                    "The service is temporarily " +
                    "unavailable. Please try " +
                    "again later.");
            }
        }

        // ─────────────────────────────
        // UPDATE STATUS
        // ─────────────────────────────
        public async Task<ResourceAllocationResponseDTO>
            UpdateStatusAsync(
                Guid id,
                UpdateAllocationStatusDTO dto)
        {
            try
            {
                var allocation = await
                    _allocationRepository
                        .GetByIdAsync(id);

                if (allocation == null)
                    throw new NotFoundException(
                        $"Resource allocation with " +
                        $"ID '{id}' was not found.");

                // Status Transition Validate karo
                ValidateStatusTransition(
                    allocation.Status,
                    dto.Status.Value);

                var oldStatus = allocation.Status;
                allocation.Status = dto.Status.Value;

                var updated = await
                    _allocationRepository
                        .UpdateAsync(allocation);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.ResourceAllocation,
                    id.ToString(),
                    new { allocation.WorkCenterID, oldStatus = oldStatus.ToString(), newStatus = dto.Status.Value.ToString() });

                return MapToResponseDTO(updated);
            }
            catch (NotFoundException)
            {
                throw;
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
                    "The service is temporarily " +
                    "unavailable. Please try " +
                    "again later.");
            }
        }

        // ─────────────────────────────
        // DELETE
        // ─────────────────────────────
        public async Task<bool> DeleteAsync(Guid id)
        {
            try
            {
                var allocation = await
                    _allocationRepository
                        .GetByIdAsync(id);

                if (allocation == null)
                    throw new NotFoundException(
                        $"Resource allocation with " +
                        $"ID '{id}' was not found.");

                // Sirf Planned ya Cancelled
                // delete ho sakta hai!
                if (allocation.Status !=
                    AllocationStatus.Planned &&
                    allocation.Status !=
                    AllocationStatus.Cancelled)
                    throw new BusinessRuleException(
                        $"Only planned or cancelled " +
                        $"allocations can be deleted." +
                        $" Current status: " +
                        $"'{allocation.Status}'.");

                _audit.Log(
                    AuditService.Actions.Deleted,
                    AuditService.Resources.ResourceAllocation,
                    id.ToString(),
                    new { allocation.WorkCenterID, status = allocation.Status.ToString() });

                return await _allocationRepository
                    .DeleteAsync(id);
            }
            catch (NotFoundException)
            {
                throw;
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
                    "The service is temporarily " +
                    "unavailable. Please try " +
                    "again later.");
            }
        }

        // ─────────────────────────────
        // PRIVATE — Status Transition
        // ─────────────────────────────
        private void ValidateStatusTransition(
            AllocationStatus current,
            AllocationStatus requested)
        {
            var validTransitions = new Dictionary
                <AllocationStatus,
                 List<AllocationStatus>>
            {
                {
                    AllocationStatus.Planned,
                    new List<AllocationStatus>
                    {
                        AllocationStatus.Confirmed,
                        AllocationStatus.Cancelled
                    }
                },
                {
                    AllocationStatus.Confirmed,
                    new List<AllocationStatus>
                    {
                        AllocationStatus.InProgress,
                        AllocationStatus.Cancelled
                    }
                },
                {
                    AllocationStatus.InProgress,
                    new List<AllocationStatus>
                    {
                        AllocationStatus.Completed
                    }
                },
                {
                    AllocationStatus.Completed,
                    new List<AllocationStatus>()
                },
                {
                    AllocationStatus.Cancelled,
                    new List<AllocationStatus>()
                }
            };

            if (current == requested)
                throw new BusinessRuleException(
                    $"The allocation is already " +
                    $"in '{current}' status.");

            if (!validTransitions[current]
                .Contains(requested))
                throw new BusinessRuleException(
                    $"Invalid status transition " +
                    $"from '{current}' to " +
                    $"'{requested}'. Valid " +
                    $"transitions: " +
                    $"{string.Join(", ", validTransitions[current])}.");
        }

        // ─────────────────────────────
        // PRIVATE — Map to DTO
        // ─────────────────────────────
        private ResourceAllocationResponseDTO
            MapToResponseDTO(ResourceAllocation a)
        {
            return new ResourceAllocationResponseDTO
            {
                AllocID = a.AllocID,
                WorkCenterID = a.WorkCenterID,
                WorkCenterName = a.WorkCenter?.Name
                    ?? "Unknown",
                WOID = a.WOID,
                OpID = a.OpID,
                StartAt = a.StartAt,
                EndAt = a.EndAt,
                AllocatedHours = a.AllocatedHours,
                Status = a.Status.ToString(),
                CreatedAt = a.CreatedAt
            };
        }
    }
}