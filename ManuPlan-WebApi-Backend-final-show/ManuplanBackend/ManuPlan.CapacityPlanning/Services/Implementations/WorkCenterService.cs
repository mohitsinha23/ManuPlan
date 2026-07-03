using System.Text.Json;
using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Services.Clients;
using ManuPlan.CapacityPlanning.Enums;
using ManuPlan.CapacityPlanning.Helpers;
using ManuPlan.CapacityPlanning.Models;
using ManuPlan.CapacityPlanning.Repositories
    .Interfaces;
using ManuPlan.CapacityPlanning.Services.Interfaces;

namespace ManuPlan.CapacityPlanning.Services
    .Implementations
{
    public class WorkCenterService : IWorkCenterService
    {
        private readonly IWorkCenterRepository
            _workCenterRepository;
        private IWorkExecutionClient _workExecutionClient;
        private ILogger<WorkCenterService> _logger;
        private readonly IResourceAllocationRepository
            _allocationRepository;
        private readonly IAuditService _audit;

        public WorkCenterService(
            IWorkCenterRepository workCenterRepository,
            IWorkExecutionClient workExecutionClient,
            ILogger<WorkCenterService> logger,
            IResourceAllocationRepository allocationRepository,
            IAuditService audit)
        {
            _workCenterRepository = workCenterRepository;
            _workExecutionClient = workExecutionClient;
            _logger = logger;
            _allocationRepository = allocationRepository;
            _audit = audit;
        }

        // ─────────────────────────────
        // GET ALL
        // ─────────────────────────────
        public async Task<IEnumerable<WorkCenterResponseDTO>> GetAllAsync()
        {
            try
            {
                var workCenters = await
                    _workCenterRepository
                        .GetAllAsync();

                return workCenters.Select(w => MapToResponseDTO(w));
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
        public async Task<WorkCenterResponseDTO>
            GetByIdAsync(Guid id)
        {
            try
            {
                var workCenter = await
                    _workCenterRepository
                        .GetByIdAsync(id);

                if (workCenter == null)
                    throw new NotFoundException(
                        $"Work center with ID '{id}'" +
                        $" was not found.");

                return MapToResponseDTO(workCenter);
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
        // CREATE
        // ─────────────────────────────
        public async Task<WorkCenterResponseDTO>
            CreateAsync(WorkCenterRequestDTO dto)
        {
            try
            {
                // Rule 1 — ShiftPatternJSON valid hai?
                if (!IsValidJson(dto.ShiftPatternJSON))
                    throw new BusinessRuleException(
                        "The shift pattern must be " +
                        "a valid JSON format.");

                // Rule 2 — Duplicate Name check
                var nameExists = await
                    _workCenterRepository
                        .IsNameExistsAsync(dto.Name);

                if (nameExists)
                    throw new DuplicateEntryException(
                        $"A work center with the name" +
                        $" '{dto.Name}' already exists.");

                var workCenter = new WorkCenter
                {
                    Name = dto.Name,
                    Type = dto.Type.Value,
                    CapacityUnits = dto.CapacityUnits
                        .Value,
                    ShiftPatternJSON =
                        dto.ShiftPatternJSON,
                    Location = dto.Location,
                    Status = WorkCenterStatus.Active,
                    CreatedAt = DateTime.UtcNow
                };

                var created = await
                    _workCenterRepository
                        .CreateAsync(workCenter);

                _audit.Log(
                    AuditService.Actions.Created,
                    AuditService.Resources.WorkCenter,
                    created.WorkCenterID.ToString(),
                    new { created.Name, type = created.Type.ToString(), created.CapacityUnits, status = "Active" });

                return MapToResponseDTO(created);
            }
            catch (NotFoundException)
            {
                throw;
            }
            catch (DuplicateEntryException)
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
        // UPDATE
        // ─────────────────────────────
        public async Task<WorkCenterResponseDTO>
            UpdateAsync(Guid id,
                UpdateWorkCenterDTO dto)
        {
            try
            {
                var workCenter = await
                    _workCenterRepository
                        .GetByIdAsync(id);

                if (workCenter == null)
                    throw new NotFoundException(
                        $"Work center with ID '{id}'" +
                        $" was not found.");

                // Rule 1 — Active hona chahiye
                if (workCenter.Status !=
                    WorkCenterStatus.Active)
                    throw new BusinessRuleException(
                        "Only active work centers " +
                        "can be updated.");

                // Rule 2 — ShiftPatternJSON valid?
                if (!IsValidJson(dto.ShiftPatternJSON))
                    throw new BusinessRuleException(
                        "The shift pattern must be " +
                        "a valid JSON format.");

                // Rule 3 — Duplicate Name —
                // excludeId se apna ID exclude karo!
                var nameExists = await
                    _workCenterRepository
                        .IsNameExistsAsync(
                            dto.Name, id);

                if (nameExists)
                    throw new DuplicateEntryException(
                        $"A work center with the name" +
                        $" '{dto.Name}' already exists.");

                workCenter.Name = dto.Name;
                workCenter.CapacityUnits =
                    dto.CapacityUnits.Value;
                workCenter.ShiftPatternJSON =
                    dto.ShiftPatternJSON;
                workCenter.Location = dto.Location;

                var updated = await
                    _workCenterRepository
                        .UpdateAsync(workCenter);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.WorkCenter,
                    id.ToString(),
                    new { workCenter.Name, workCenter.CapacityUnits });

                return MapToResponseDTO(updated);
            }
            catch (NotFoundException)
            {
                throw;
            }
            catch (DuplicateEntryException)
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
        // UPDATE STATUS
        // ─────────────────────────────
        public async Task<WorkCenterResponseDTO>
            UpdateStatusAsync(
                Guid id,
                UpdateWorkCenterStatusDTO dto)
        {
            try
            {
                var workCenter = await
                    _workCenterRepository
                        .GetByIdAsync(id);

                if (workCenter == null)
                    throw new NotFoundException(
                        $"Work center with ID '{id}'" +
                        $" was not found.");

                // Same Status check
                if (workCenter.Status == dto.Status)
                    throw new BusinessRuleException(
                        $"The work center is already" +
                        $" in '{dto.Status}' status.");

                var oldStatus = workCenter.Status;
                workCenter.Status = dto.Status.Value;

                var updated = await
                    _workCenterRepository
                        .UpdateAsync(workCenter);

                _audit.Log(
                    AuditService.Actions.Updated,
                    AuditService.Resources.WorkCenter,
                    id.ToString(),
                    new { workCenter.Name, oldStatus = oldStatus.ToString(), newStatus = dto.Status.Value.ToString() });

                if (oldStatus != WorkCenterStatus.UnderMaintenance && dto.Status == WorkCenterStatus.UnderMaintenance)
                {
                    _logger.LogInformation(
                        "workCenter {id} -> UnderMaintenance." +
                        "Notifying WorkExecution to hold " +
                        "InProgress operations.", id);
                }

                var held = await _workExecutionClient.HoldOperationsByWorkCenterAsync(id);

                if (!held)
                {
                    _logger.LogError(
                        "WorkExecution did not confirm hold " +
                        "for WorkCenter {Id}. " +
                        "Operation may still be InProgress.", id);
                }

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
                var workCenter = await
                    _workCenterRepository
                        .GetByIdAsync(id);

                if (workCenter == null)
                    throw new NotFoundException(
                        $"Work center with ID '{id}'" +
                        $" was not found.");

                // Rule — Active WorkCenter delete
                // nahi ho sakta!
                if (workCenter.Status ==
                    WorkCenterStatus.Active)
                    throw new BusinessRuleException(
                        "An active work center " +
                        "cannot be deleted. Please " +
                        "deactivate it first.");

                _audit.Log(
                    AuditService.Actions.Deleted,
                    AuditService.Resources.WorkCenter,
                    id.ToString(),
                    new { workCenter.Name, status = workCenter.Status.ToString() });

                return await _workCenterRepository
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

        public async Task<IEnumerable<WorkCenterLoadDto>> GetWorkCenterLoadsAsync()

        {

            try

            {

                var workCenters = await

                    _workCenterRepository.GetAllAsync();

                var now = DateTime.UtcNow;

                var result = new List<WorkCenterLoadDto>();

                foreach (var wc in workCenters)

                {

                    // UnderMaintenance — skip load calculation

                    // entirely, just flag it

                    if (wc.Status == WorkCenterStatus.UnderMaintenance)

                    {

                        result.Add(new WorkCenterLoadDto

                        {

                            WorkCenterID = wc.WorkCenterID,

                            Name = wc.Name,

                            Type = wc.Type.ToString(),

                            CapacityUnits = wc.CapacityUnits,

                            AllocatedHours = 0,

                            LoadPercent = 0,

                            ActiveAllocations = 0,

                            IsUnderMaintenance = true

                        });

                        continue;

                    }

                    // Inactive — skip entirely, don't show

                    if (wc.Status == WorkCenterStatus.Inactive)

                        continue;

                    // Active — fetch allocations and calculate load

                    var allocations = await

                        _allocationRepository

                            .GetByWorkCenterAsync(wc.WorkCenterID);

                    // Only count allocations that are:

                    //   - Not Cancelled or Completed

                    //   - EndAt is in the future (not expired)

                    var active = allocations

                        .Where(a =>

                            a.Status != AllocationStatus.Cancelled &&

                            a.Status != AllocationStatus.Completed &&

                            a.EndAt >= now)

                        .ToList();

                    var bookedHours = active

                        .Sum(a => a.AllocatedHours);

                    // CapacityUnits = daily capacity hours

                    // Load % = booked hours / daily capacity × 100

                    // Capped at 100%

                    var loadPercent = wc.CapacityUnits > 0

                        ? Math.Min(

                            Math.Round(

                                (bookedHours / wc.CapacityUnits) * 100, 0),

                            100)

                        : 0;

                    result.Add(new WorkCenterLoadDto

                    {

                        WorkCenterID = wc.WorkCenterID,

                        Name = wc.Name,

                        Type = wc.Type.ToString(),

                        CapacityUnits = wc.CapacityUnits,

                        AllocatedHours = bookedHours,

                        LoadPercent = loadPercent,

                        ActiveAllocations = active.Count,

                        IsUnderMaintenance = false

                    });

                }

                // Sort — maintenance ones last,

                // then by load % descending

                return result

                    .OrderBy(r => r.IsUnderMaintenance)

                    .ThenByDescending(r => r.LoadPercent);

            }

            catch (Exception ex) when (

                ex is Microsoft.Data.SqlClient.SqlException ||

                ex is TimeoutException)

            {

                throw new ServiceUnavailableException(

                    "The service is temporarily " +

                    "unavailable. Please try again later.");

            }

        }


        // ─────────────────────────────
        // PRIVATE — Map to DTO
        // ─────────────────────────────
        private WorkCenterResponseDTO MapToResponseDTO(
            WorkCenter w)
        {
            return new WorkCenterResponseDTO
            {
                WorkCenterID = w.WorkCenterID,
                Name = w.Name,
                Type = w.Type.ToString(),
                CapacityUnits = w.CapacityUnits,
                ShiftPattern = ParseJson(
                    w.ShiftPatternJSON),
                Location = w.Location,
                Status = w.Status.ToString(),
                CreatedAt = w.CreatedAt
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
                return JsonSerializer
                    .Deserialize<object>(
                        jsonString,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive
                                = true
                        });
            }
            catch
            {
                return jsonString;
            }
        }

        // ─────────────────────────────
        // PRIVATE — Validate JSON
        // ─────────────────────────────
        private bool IsValidJson(string jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return false;

            try
            {
                JsonSerializer.Deserialize<object>(
                    jsonString);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}