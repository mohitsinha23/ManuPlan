using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Models;
using ManuPlan.ReportAndKPI.Services;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.ReportAndKPI.Controllers
{
    [ApiController]
    [Route("api/reporting/[controller]")]
    [Authorize]  // ← ADD
    public class AuditPackagesController : ControllerBase
    {
        private readonly IAuditPackageService _service;
        private readonly ILogger<AuditPackagesController> _logger;

        public AuditPackagesController(IAuditPackageService service, ILogger<AuditPackagesController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Auditor,Finance")]  // ← ADD
        public async Task<ActionResult<IEnumerable<AuditPackage>>> GetAll([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            try
            {
                var packages = await _service.GetAllAsync(from, to);
                return Ok(packages);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit packages.");
                return StatusCode(500, new { message = "Failed to fetch audit packages.", error = ex.Message });
            }
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Auditor,Finance")]  // ← ADD
        public async Task<ActionResult<AuditPackage>> GetById(Guid id)
        {
            try
            {
                var package = await _service.GetByIdAsync(id);
                if (package is null) return NotFound(new { message = $"AuditPackage {id} not found." });
                return Ok(package);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit package {Id}.", id);
                return StatusCode(500, new { message = "Failed to fetch audit package.", error = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Auditor")]  // ← ADD
        public async Task<ActionResult<AuditPackage>> Create([FromBody] AuditPackageCreateDto dto)
        {
            try
            {
                if (dto.PeriodEnd < dto.PeriodStart)
                    return BadRequest(new { message = "PeriodEnd must be on or after PeriodStart." });
                var package = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = package.PackageID }, package);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating audit package.");
                return StatusCode(500, new { message = "Failed to create audit package.", error = ex.Message });
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Auditor")]  // ← ADD
        public async Task<IActionResult> Update(Guid id, [FromBody] AuditPackageUpdateDto dto)
        {
            try
            {
                if (dto.PeriodEnd < dto.PeriodStart)
                    return BadRequest(new { message = "PeriodEnd must be on or after PeriodStart." });
                var ok = await _service.UpdateAsync(id, dto);
                if (!ok) return NotFound(new { message = $"AuditPackage {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating audit package {Id}.", id);
                return StatusCode(500, new { message = "Failed to update audit package.", error = ex.Message });
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]  // ← ADD
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var ok = await _service.DeleteAsync(id);
                if (!ok) return NotFound(new { message = $"AuditPackage {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting audit package {Id}.", id);
                return StatusCode(500, new { message = "Failed to delete audit package.", error = ex.Message });
            }
        }
    }
}