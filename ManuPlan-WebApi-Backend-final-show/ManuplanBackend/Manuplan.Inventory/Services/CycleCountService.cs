// Services/CycleCountService.cs

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ManuPlan.Inventory.Data;
using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Models.InterService;
using ManuPlan.Inventory.Repositories;
using ManuPlan.Inventory.Services.Clients;

namespace ManuPlan.Inventory.Services;

public class CycleCountService : ICycleCountService
{
    private readonly ICycleCountRepository _repository;
    private readonly IInventoryRepository _inventoryRepo;
    private readonly IMaterialMovementService _movements;
    private readonly IQualityClientService _qualityClient;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IHttpContextAccessor _accessor;
    private readonly IConfiguration _config;
    private readonly ILogger<CycleCountService> _logger;
    private readonly IAuditService _audit;

    public CycleCountService(
        ICycleCountRepository repository,
        IInventoryRepository inventoryRepo,
        IMaterialMovementService movements,
        IQualityClientService qualityClient,
        IHttpClientFactory httpFactory,
        IHttpContextAccessor accessor,
        IConfiguration config,
        ILogger<CycleCountService> logger,
        IAuditService audit)
    {
        _repository = repository;
        _inventoryRepo = inventoryRepo;
        _movements = movements;
        _qualityClient = qualityClient;
        _httpFactory = httpFactory;
        _accessor = accessor;
        _config = config;
        _logger = logger;
        _audit  = audit;
    }

    public async Task<IEnumerable<CycleCountDto>> GetAllAsync()
    {
        var items = await _repository.GetAllAsync();
        var result = new List<CycleCountDto>();
        foreach (var item in items)
            result.Add(await MapToDtoWithSystemQtyAsync(item));
        return result;
    }

    public async Task<CycleCountDto?> GetByIdAsync(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        return item is null ? null : await MapToDtoWithSystemQtyAsync(item);
    }

    public async Task<IEnumerable<CycleCountDto>> GetByLocationAsync(int locationId)
    {
        var items = await _repository.GetByLocationAsync(locationId);
        var result = new List<CycleCountDto>();
        foreach (var item in items)
            result.Add(await MapToDtoWithSystemQtyAsync(item));
        return result;
    }

    public async Task<CycleCountDto> CreateAsync(CreateCycleCountDto dto)
    {
        var systemQty = await GetSystemQtyAsync(dto.ProductID, dto.LocationID, dto.LotBatch);

        var cycleCount = new CycleCount
        {
            LocationID = dto.LocationID,
            ProductID = dto.ProductID,
            LotBatch = dto.LotBatch,
            CountedQty = dto.CountedQty,
            CountedAt = dto.CountedAt ?? DateTimeOffset.UtcNow,
            PerformedByFK = dto.PerformedByFK,
            Discrepancy = dto.CountedQty - systemQty,
            Status = dto.Status
        };
        var created = await _repository.CreateAsync(cycleCount);
        _audit.Log(
            AuditService.Actions.Created,
            AuditService.Resources.CycleCount,
            created.CountID.ToString(),
            new { created.LocationID, created.ProductID, created.CountedQty, created.Discrepancy });

        if (dto.CountedQty > 0 && Math.Abs(created.Discrepancy) > dto.CountedQty * 0.10m)
        {
            _logger.LogInformation(
                "CycleCount {CountID} has significant discrepancy ({Discrepancy}/{CountedQty}) — triggering Quality NonConformance",
                created.CountID, created.Discrepancy, dto.CountedQty);

            var ncDto = new InterServiceNonConformanceDto
            {
                RelatedWOID = Guid.Empty,
                DetectedAt = created.CountedAt.UtcDateTime,
                DetectedByFK = dto.PerformedByFK,
                Description = $"Cycle count discrepancy on lot {dto.LotBatch ?? "N/A"} at location {dto.LocationID}: " +
                              $"counted {dto.CountedQty}, discrepancy {created.Discrepancy}",
                Severity = "Minor",
                Disposition = null,
                CAPAJSON = "{}",
                Status = "Open"
            };
            await _qualityClient.CreateNonConformanceAsync(ncDto);
        }

        // Any non-zero variance → alert Admin + Supervisor so a Supervisor can resolve it.
        if (created.Discrepancy != 0m)
        {
            var msg = $"Cycle count CC-{created.CountID}: variance {created.Discrepancy:+0.####;-0.####;0} " +
                      $"(counted {created.CountedQty}, system {created.CountedQty - created.Discrepancy}) " +
                      $"at location {created.LocationID}. Awaiting supervisor resolution.";
            _ = NotifyRoleAsync("Admin",      created.CountID.ToString(), msg, NotificationSeverityLevel.Warning);
            _ = NotifyRoleAsync("Supervisor", created.CountID.ToString(), msg, NotificationSeverityLevel.Warning);
        }

        return await MapToDtoWithSystemQtyAsync(created);
    }

    public async Task<CycleCountDto?> ResolveAsync(int id, ResolveCycleCountDto dto, Guid supervisorUserId)
    {
        if (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length < 5)
            throw new ArgumentException("Resolution reason is required (min 5 characters).");
        if (dto.Reason.Length > 500)
            throw new ArgumentException("Resolution reason must be 500 characters or fewer.");
        if (dto.Action == CycleCountStatus.Pending)
            throw new ArgumentException("Cannot resolve a count back to Pending. Pick Confirmed, Adjusted, or Disputed.");

        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return null;
        if (existing.IsResolved) return await MapToDtoWithSystemQtyAsync(existing); // idempotent — return current state

        // If Adjusted, correct Inventories.QuantityOnHand to match the counted amount,
        // and log it as an Adjustment material movement (full audit trail).
        if (dto.Action == CycleCountStatus.Adjusted)
        {
            await ApplyAdjustmentAsync(existing, supervisorUserId);
        }

        existing.Status = dto.Action;
        existing.ResolvedByFK = supervisorUserId;
        existing.ResolvedAt = DateTimeOffset.UtcNow;
        existing.ResolutionReason = dto.Reason.Trim();
        existing.IsResolved = true;

        var updated = await _repository.UpdateAsync(existing);
        _audit.Log(
            AuditService.Actions.Updated,
            AuditService.Resources.CycleCount,
            id.ToString(),
            new { action = "Resolved", outcome = dto.Action.ToString(), supervisorUserId, reason = dto.Reason });

        // Note: Material counter sees the resolution + reason directly on the Cycle Counts page
        // (Resolution column). A per-user notification would require a new POST endpoint on the
        // Notification module, which isn't in scope.

        return await MapToDtoWithSystemQtyAsync(updated);
    }

    private async Task ApplyAdjustmentAsync(CycleCount count, Guid supervisorUserId)
    {
        // Find the matching inventory row (by Product + Location + LotBatch). Sum if multiple
        // serial-split rows exist for the same key.
        var lot = count.LotBatch ?? string.Empty;
        var matching = (await _inventoryRepo.GetByProductAsync(count.ProductID))
            .Where(i => i.LocationID == count.LocationID && (i.LotBatch ?? string.Empty) == lot)
            .ToList();

        var currentQty = matching.Sum(i => i.QuantityOnHand);
        var delta = count.CountedQty - currentQty;
        if (delta == 0) return; // nothing to adjust

        if (matching.Count > 0)
        {
            // Apply the delta to the first matching record (or distribute if needed).
            // For simplicity: put it all on the most-recently-updated row.
            var target = matching.OrderByDescending(i => i.LastUpdatedAt).First();
            target.QuantityOnHand += delta;
            target.LastUpdatedAt = DateTimeOffset.UtcNow;
            await _inventoryRepo.UpdateAsync(target);
        }
        else if (count.CountedQty > 0)
        {
            // No inventory row existed → create one to reflect the discovered stock.
            await _inventoryRepo.CreateAsync(new InventoryRecord
            {
                ProductID = count.ProductID,
                LocationID = count.LocationID,
                LotBatch = string.IsNullOrEmpty(lot) ? $"CC-{count.CountID}" : lot,
                QuantityOnHand = count.CountedQty,
                QuantityReserved = 0m,
                ReorderPoint = 0m,
                LastUpdatedAt = DateTimeOffset.UtcNow
            });
        }

        // Audit-quality material movement so the adjustment is visible in the movement log.
        var movementLot = string.IsNullOrEmpty(lot) ? $"CC-{count.CountID}" : lot;
        await _movements.CreateAsync(new CreateMaterialMovementDto
        {
            ProductID = count.ProductID,
            FromLocationID = delta < 0 ? count.LocationID : (int?)null,
            ToLocationID   = delta > 0 ? count.LocationID : (int?)null,
            LotBatch = movementLot,
            Quantity = Math.Abs(delta),
            PerformedByFK = supervisorUserId,
            PerformedAt = DateTimeOffset.UtcNow,
            Reason = MaterialMovementReason.Adjustment,
            ReferenceID = null   // CycleCount IDs are ints, not Guids — leave null; LotBatch carries the CC-id link
        });
    }

    // --- Notification helpers ----------------------------------------------------

    private enum NotificationSeverityLevel { Info, Warning, Critical }

    private async Task NotifyRoleAsync(string role, string entityId, string message, NotificationSeverityLevel severity)
    {
        try
        {
            var token = ExtractBearer();
            if (token is null) return;
            var payload = new
            {
                targetRole = role,
                entityID = entityId,
                message,
                category = "Inventory",
                severity = severity.ToString()
            };
            await PostNotificationAsync("role", payload, token);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Role notification failed for role {Role} entity {Entity}. Main flow unaffected.", role, entityId);
        }
    }

    private async Task PostNotificationAsync(string subPath, object payload, string token)
    {
        var notifBase = _config["NotificationService:Url"] ?? "http://localhost:5011";
        var url = $"{notifBase}/api/notifications/{subPath}";

        var client = _httpFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        await client.PostAsync(url, content);
    }

    private string? ExtractBearer()
    {
        var raw = _accessor.HttpContext?.Request.Headers["Authorization"].ToString();
        if (string.IsNullOrEmpty(raw)) return null;
        return raw.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? raw[7..] : raw;
    }

    public async Task<CycleCountDto?> UpdateAsync(int id, UpdateCycleCountDto dto)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null) return null;

        existing.CountedQty = dto.CountedQty;
        existing.CountedAt = dto.CountedAt;
        existing.PerformedByFK = dto.PerformedByFK;
        existing.Discrepancy = dto.Discrepancy;
        existing.Status = dto.Status;

        var updated = await _repository.UpdateAsync(existing);
        _audit.Log(
            AuditService.Actions.Updated,
            AuditService.Resources.CycleCount,
            id.ToString(),
            new { existing.LocationID, existing.ProductID, dto.CountedQty, dto.Discrepancy });
        return await MapToDtoWithSystemQtyAsync(updated);
    }

    private async Task<decimal> GetSystemQtyAsync(Guid productId, int locationId, string? lotBatch)
    {
        var rows = await _inventoryRepo.GetByProductAsync(productId);
        return rows
            .Where(i => i.LocationID == locationId
                        && (string.IsNullOrEmpty(lotBatch) || i.LotBatch == lotBatch))
            .Sum(i => i.QuantityOnHand);
    }

    private async Task<CycleCountDto> MapToDtoWithSystemQtyAsync(CycleCount c)
    {
        var systemQty = await GetSystemQtyAsync(c.ProductID, c.LocationID, c.LotBatch);
        return new CycleCountDto
        {
            CountID = c.CountID,
            LocationID = c.LocationID,
            LocationName = c.Location?.Name ?? string.Empty,
            ProductID = c.ProductID,
            LotBatch = c.LotBatch,
            CountedQty = c.CountedQty,
            SystemQty = systemQty,
            CountedAt = c.CountedAt,
            PerformedByFK = c.PerformedByFK,
            Discrepancy = c.Discrepancy,
            Status = c.Status,
            ResolvedByFK = c.ResolvedByFK,
            ResolvedAt = c.ResolvedAt,
            ResolutionReason = c.ResolutionReason,
            IsResolved = c.IsResolved
        };
    }
}
