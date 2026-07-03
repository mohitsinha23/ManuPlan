using ManuPlan.Inventory.Enums;
using ManuPlan.Inventory.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.Inventory.Controllers;

// Read-only metric endpoints consumed by ReportAndKPI's aggregation service.
[ApiController]
[Route("api/v1/inventory/metrics")]
[Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]
public class MetricsController : ControllerBase
{
    private readonly IInventoryRepository _inventory;
    private readonly IMaterialMovementRepository _movements;
    private readonly ICycleCountRepository _cycleCounts;
    private readonly ILogger<MetricsController> _logger;

    public MetricsController(
        IInventoryRepository inventory,
        IMaterialMovementRepository movements,
        ICycleCountRepository cycleCounts,
        ILogger<MetricsController> logger)
    {
        _inventory = inventory;
        _movements = movements;
        _cycleCounts = cycleCounts;
        _logger = logger;
    }

    // Current stock levels — Inventory module does not retain historical snapshots,
    // so this returns the live view. The asOfDate query parameter is accepted for
    // API symmetry but is not used to time-travel.
    [HttpGet("levels")]
    public async Task<IActionResult> GetLevels([FromQuery] DateTime? asOfDate)
    {
        try
        {
            var levels = await _inventory.GetAllAsync();
            var data = levels.Select(i => new
            {
                InventoryId = i.InventoryID,
                i.ProductID,
                Location = i.Location?.Name ?? string.Empty,
                i.QuantityOnHand,
                i.QuantityReserved,
                i.ReorderPoint,
                IsStockOut = i.QuantityOnHand == 0,
                IsBelowReorderPoint = i.QuantityOnHand < i.ReorderPoint
            }).ToList();

            return Ok(new { success = true, data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Metrics.GetLevels failed");
            return StatusCode(500, new { success = false, message = "Failed to fetch inventory levels." });
        }
    }

    [HttpGet("movements")]
    public async Task<IActionResult> GetMovements(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to)
    {
        try
        {
            var movements = (await _movements.GetByDateRangeAsync(from, to)).ToList();

            var data = new
            {
                TotalIssues = movements.Count(m => m.Reason == MaterialMovementReason.WOIssue),
                TotalReceives = movements.Count(m => m.Reason == MaterialMovementReason.GoodsReceipt),
                TotalAdjustments = movements.Count(m => m.Reason == MaterialMovementReason.Adjustment),
                TotalTransfers = movements.Count(m => m.Reason == MaterialMovementReason.Transfer),
                TotalReturns = movements.Count(m => m.Reason == MaterialMovementReason.WOReturn),
                TotalMovements = movements.Count,
                DateFrom = from,
                DateTo = to
            };

            return Ok(new { success = true, data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Metrics.GetMovements failed");
            return StatusCode(500, new { success = false, message = "Failed to fetch movement metrics." });
        }
    }

    [HttpGet("cycle-counts")]
    public async Task<IActionResult> GetCycleCounts(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to)
    {
        try
        {
            var counts = (await _cycleCounts.GetByDateRangeAsync(from, to)).ToList();

            var data = counts.Select(c => new
            {
                CycleCountId = c.CountID,
                c.ProductID,
                CountedQty = c.CountedQty,
                Discrepancy = c.Discrepancy,
                c.CountedAt
            }).ToList();

            return Ok(new { success = true, data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Metrics.GetCycleCounts failed");
            return StatusCode(500, new { success = false, message = "Failed to fetch cycle count metrics." });
        }
    }
}
