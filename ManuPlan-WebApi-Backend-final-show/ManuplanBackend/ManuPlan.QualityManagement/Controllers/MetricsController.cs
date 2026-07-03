using ManuPlan.QualityManagement.Enums;
using ManuPlan.QualityManagement.Helpers;
using ManuPlan.QualityManagement.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.QualityManagement.Controllers;

// Read-only metric endpoints consumed by ReportAndKPI's aggregation service.
[ApiController]
[Route("api/quality/[controller]")]
[Produces("application/json")]
[Authorize(Roles = "Admin,Quality,Supervisor,Finance,Auditor,Planner")]
public class MetricsController : ControllerBase
{
    private readonly IInspectionResultRepository _inspections;
    private readonly INonConformanceRepository _ncs;
    private readonly ILogger<MetricsController> _logger;

    public MetricsController(
        IInspectionResultRepository inspections,
        INonConformanceRepository ncs,
        ILogger<MetricsController> logger)
    {
        _inspections = inspections;
        _ncs = ncs;
        _logger = logger;
    }

    [HttpGet("inspections")]
    public async Task<IActionResult> GetInspections(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        [FromQuery] Guid? productId)
    {
        try
        {
            var results = await _inspections.GetByDateRangeAsync(productId, from, to);
            var passed = results.Count(r => r.Verdict == InspectionVerdict.Pass);
            var failed = results.Count(r => r.Verdict == InspectionVerdict.Fail);
            var total = results.Count;

            var data = new
            {
                TotalInspected = total,
                Passed = passed,
                Failed = failed,
                PassRate = total > 0 ? (decimal)passed / total : 0m,
                DateFrom = from,
                DateTo = to
            };

            return Ok(ApiResponse<object>.SuccessResponse(data, "Inspection metrics fetched"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Metrics.GetInspections failed");
            return StatusCode(500, ApiResponse<object>.FailResponse("Failed to fetch inspection metrics."));
        }
    }

    [HttpGet("non-conformances")]
    public async Task<IActionResult> GetNonConformances(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to)
    {
        try
        {
            var ncs = await _ncs.GetByDateRangeAsync(null, from, to);

            var data = new
            {
                CriticalCount = ncs.Count(n => n.Severity == NCSeverity.Critical),
                MajorCount = ncs.Count(n => n.Severity == NCSeverity.Major),
                MinorCount = ncs.Count(n => n.Severity == NCSeverity.Minor),
                TotalCount = ncs.Count,
                ReworkCount = ncs.Count(n => n.Disposition == NCDisposition.Rework),
                ScrapCount = ncs.Count(n => n.Disposition == NCDisposition.Scrap),
                UseAsIsCount = ncs.Count(n => n.Disposition == NCDisposition.UseAsIs),
                ReturnToSupplierCount = ncs.Count(n => n.Disposition == NCDisposition.ReturnToSupplier),
                DateFrom = from,
                DateTo = to
            };

            return Ok(ApiResponse<object>.SuccessResponse(data, "Non-conformance metrics fetched"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Metrics.GetNonConformances failed");
            return StatusCode(500, ApiResponse<object>.FailResponse("Failed to fetch non-conformance metrics."));
        }
    }

    [HttpGet("non-conformance-details")]
    public async Task<IActionResult> GetNonConformanceDetails(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        [FromQuery] Guid? productId)
    {
        try
        {
            var ncs = await _ncs.GetByDateRangeAsync(productId, from, to);
            var data = ncs.Select(n => new
            {
                NonConformanceId = n.NCID,
                WorkOrderId = n.RelatedWOID,
                n.Description,
                Severity = n.Severity.ToString(),
                Disposition = n.Disposition?.ToString(),
                Status = n.Status.ToString(),
                n.DetectedAt
            }).ToList();

            return Ok(ApiResponse<object>.SuccessResponse(data, "Non-conformance details fetched"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Metrics.GetNonConformanceDetails failed");
            return StatusCode(500, ApiResponse<object>.FailResponse("Failed to fetch non-conformance details."));
        }
    }
}
