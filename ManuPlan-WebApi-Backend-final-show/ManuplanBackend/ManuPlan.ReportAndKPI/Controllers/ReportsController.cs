
using System.Security.Claims;
using System.Text.Json;
using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Enums;
using ManuPlan.ReportAndKPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.ReportAndKPI.Controllers
{
    [ApiController]
    [Route("api/reporting/[controller]")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _service;
        private readonly IReportAggregationService _aggregation;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(
            IReportService service,
            IReportAggregationService aggregation,
            ILogger<ReportsController> logger)
        {
            _service = service;
            _aggregation = aggregation;
            _logger = logger;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor,Quality")]
        public async Task<ActionResult<IEnumerable<ReportResponseDto>>> GetAll([FromQuery] ReportScope? scope,
[FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            try
            {
                var reports = await _service.GetAllAsync(scope, from, to);
                return Ok(reports);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching reports.");
                return StatusCode(500, new { message = "Failed to fetch reports.", error = ex.Message });
            }
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor,Quality")]
        public async Task<ActionResult<ReportResponseDto>> GetById(Guid id)
        {
            try
            {
                var report = await _service.GetByIdAsync(id);
                if (report is null) return NotFound(new { message = $"Report {id} not found." });
                return Ok(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching report {Id}.", id);
                return StatusCode(500, new { message = "Failed to fetch report.", error = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Finance,Planner")]
        public async Task<ActionResult<ReportResponseDto>> Create([FromBody] ReportCreateDto dto)
        {
            try
            {
                var report = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = report.ReportID }, report);
            }
            catch (ArgumentException ex)
            {
                // PDF rule #4: validation failure → 400.
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating report.");
                return StatusCode(500, new { message = "Failed to create report.", error = ex.Message });
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Finance,Planner")]
        public async Task<IActionResult> Update(Guid id, [FromBody] ReportUpdateDto dto)
        {
            try
            {
                var ok = await _service.UpdateAsync(id, dto);
                if (!ok) return NotFound(new { message = $"Report {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating report {Id}.", id);
                return StatusCode(500, new { message = "Failed to update report.", error = ex.Message });
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var ok = await _service.DeleteAsync(id);
                if (!ok) return NotFound(new { message = $"Report {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting report {Id}.", id);
                return StatusCode(500, new { message = "Failed to delete report.", error = ex.Message });
            }
        }

        // Aggregates metrics from WorkExecution, Quality, Inventory and CSFR
        // and stores the result as a new Report row (Report.MetricsJSON is populated
        // from real upstream data instead of being supplied by the caller).
        [HttpPost("generate")]
        [Authorize(Roles = "Admin,Finance,Planner,Quality,Auditor")]
        public async Task<ActionResult<ReportResponseDto>> Generate([FromBody] GenerateReportRequestDto request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Scope))
                    return BadRequest(new { message = "Scope is required." });

                if (request.DateTo < request.DateFrom)
                    return BadRequest(new { message = "DateTo must be greater than or equal to DateFrom." });

                if (!Enum.TryParse<ReportScope>(request.Scope, ignoreCase: true, out var scope))
                    return BadRequest(new { message = $"Unknown scope '{request.Scope}'. Allowed: Production, Quality, Inventory, Finance." });

                object metrics = scope switch
                {
                    ReportScope.Production => await _aggregation.GenerateProductionAsync(request.ProductId, request.DateFrom, request.DateTo),
                    ReportScope.Quality    => await _aggregation.GenerateQualityAsync(request.ProductId, request.DateFrom, request.DateTo),
                    ReportScope.Inventory  => await _aggregation.GenerateInventoryAsync(request.DateFrom, request.DateTo),
                    ReportScope.Finance    => await _aggregation.GenerateFinanceAsync(request.DateFrom, request.DateTo),
                    _ => throw new InvalidOperationException($"Unhandled scope {scope}")
                };

                var generatedBy = TryGetUserId(out var userId) ? userId : Guid.Empty;

                var createDto = new ReportCreateDto
                {
                    Scope = scope,
                    ParametersJSON = JsonSerializer.Serialize(request),
                    MetricsJSON = JsonSerializer.Serialize(metrics),
                    GeneratedByFK = generatedBy,
                    ReportURI = string.Empty
                };

                var saved = await _service.CreateAsync(createDto);
                return CreatedAtAction(nameof(GetById), new { id = saved.ReportID }, saved);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating {Scope} report.", request.Scope);
                return StatusCode(500, new { message = "Failed to generate report.", error = ex.Message });
            }
        }

        // JWT issued by IAMM puts the user ID in the "sub" or NameIdentifier claim.
        private bool TryGetUserId(out Guid userId)
        {
            var claim = User.FindFirst("sub")
                ?? User.FindFirst(ClaimTypes.NameIdentifier)
                ?? User.FindFirst("userId");

            if (claim is not null && Guid.TryParse(claim.Value, out userId))
                return true;

            userId = Guid.Empty;
            return false;
        }
    }
}