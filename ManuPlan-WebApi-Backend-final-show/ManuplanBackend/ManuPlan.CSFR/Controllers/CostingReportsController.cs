using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Services;
using Microsoft.AspNetCore.Authorization;  
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.CSFR.Controllers
{
    [ApiController]
    [Route("api/costing/[controller]")]
    [Authorize(Roles = "Admin,Finance,Auditor")]  
    public class CostingReportsController : ControllerBase
    {
        private readonly ICostingReportService _service;
        private readonly ILogger<CostingReportsController> _logger;

        public CostingReportsController(ICostingReportService service, ILogger<CostingReportsController> logger)
        {
            _service = service;
            _logger = logger;
        }

      
        [HttpGet("variance/{woid:guid}")]
        [Authorize(Roles = "Admin,Finance,Auditor")]
        public async Task<ActionResult<VarianceDto>> GetVariance(Guid woid, [FromQuery] decimal standardCost)
        {
            try
            {
                var result = await _service.GetVarianceAsync(woid, standardCost);
                return Ok(result);
            }
            catch (ArgumentException ex)           // ← ADD THIS
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error computing variance for WOID {Woid}.", woid);
                return StatusCode(500, new { message = "Failed to compute variance.", error = ex.Message });
            }
        }


        [HttpGet("gl-export")]
        [Authorize(Roles = "Admin,Finance")]  
        public async Task<ActionResult<IEnumerable<GLExportLineDto>>> GetGLExport(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            try
            {
                var result = await _service.GetGLExportAsync(from, to);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating GL export.");
                return StatusCode(500, new { message = "Failed to generate GL export.", error = ex.Message });
            }
        }

     
        [HttpGet("scrap-rate")]
        [Authorize(Roles = "Admin,Finance,Auditor")]  // ← ADD
        public async Task<ActionResult<ScrapRateDto>> GetScrapRate(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            try
            {
                var result = await _service.GetScrapRateAsync(from, to);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error computing scrap rate.");
                return StatusCode(500, new { message = "Failed to compute scrap rate.", error = ex.Message });
            }
        }

        [HttpGet("cost-summary")]
        [Authorize(Roles = "Admin,Finance,Auditor")]  // ← ADD
        public async Task<ActionResult<CostSummaryDto>> GetCostSummary(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            try
            {
                var result = await _service.GetCostSummaryAsync(from, to);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error computing cost summary.");
                return StatusCode(500, new { message = "Failed to compute cost summary.", error = ex.Message });
            }
        }
    }
}
