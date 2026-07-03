using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Services;
using Microsoft.AspNetCore.Authorization;  
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.ReportAndKPI.Controllers
{
    [ApiController]
    [Route("api/reporting/[controller]")]
    [Authorize] 
    public class KPIsController : ControllerBase
    {
        private readonly IKPIService _service;
        private readonly ILogger<KPIsController> _logger;

        public KPIsController(IKPIService service, ILogger<KPIsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor,Quality")] 
        public async Task<ActionResult<IEnumerable<KPI>>> GetAll([FromQuery] string? reportingPeriod)
        {
            try
            {
                var kpis = await _service.GetAllAsync(reportingPeriod);
                return Ok(kpis);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching KPIs.");
                return StatusCode(500, new { message = "Failed to fetch KPIs.", error = ex.Message });
            }
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor,Quality")]  
        public async Task<ActionResult<KPI>> GetById(Guid id)
        {
            try
            {
                var kpi = await _service.GetByIdAsync(id);
                if (kpi is null) return NotFound(new { message = $"KPI {id} not found." });
                return Ok(kpi);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching KPI {Id}.", id);
                return StatusCode(500, new { message = "Failed to fetch KPI.", error = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Finance")] 
        public async Task<ActionResult<KPI>> Create([FromBody] KPICreateDto dto)
        {
            try
            {
                var kpi = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = kpi.KPIID }, kpi);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating KPI.");
                return StatusCode(500, new { message = "Failed to create KPI.", error = ex.Message });
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Finance")]  
        public async Task<IActionResult> Update(Guid id, [FromBody] KPIUpdateDto dto)
        {
            try
            {
                var ok = await _service.UpdateAsync(id, dto);
                if (!ok) return NotFound(new { message = $"KPI {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating KPI {Id}.", id);
                return StatusCode(500, new { message = "Failed to update KPI.", error = ex.Message });
            }
        }

        [HttpPost("{id:guid}/snapshot")]
        [Authorize(Roles = "Admin,Finance,Planner")]  
        public async Task<ActionResult<KPI>> Snapshot(Guid id, [FromBody] KPISnapshotDto dto)
        {
            try
            {
                var kpi = await _service.SnapshotAsync(id, dto);
                if (kpi is null) return NotFound(new { message = $"KPI {id} not found." });
                return Ok(kpi);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error snapshotting KPI {Id}.", id);
                return StatusCode(500, new { message = "Failed to snapshot KPI.", error = ex.Message });
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]  
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var ok = await _service.DeleteAsync(id);
                if (!ok) return NotFound(new { message = $"KPI {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting KPI {Id}.", id);
                return StatusCode(500, new { message = "Failed to delete KPI.", error = ex.Message });
            }
        }
    }
}