using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Services;
using Microsoft.AspNetCore.Authorization;  
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.CSFR.Controllers
{
    [ApiController]
    [Route("api/costing/[controller]")]
    [Authorize]  
    public class CostCentersController : ControllerBase
    {
        private readonly ICostCenterService _service;
        private readonly ILogger<CostCentersController> _logger;

        public CostCentersController(ICostCenterService service, ILogger<CostCentersController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Finance,Auditor")]  // ← ADD
        public async Task<ActionResult<IEnumerable<CostCenter>>> GetAll([FromQuery] EntityStatus? status)
        {
            try
            {
                var result = await _service.GetAllAsync(status);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching cost centers.");
                return StatusCode(500, new { message = "Failed to fetch cost centers.", error = ex.Message });
            }
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Finance,Auditor")]  // ← ADD
        public async Task<ActionResult<CostCenter>> GetById(Guid id)
        {
            try
            {
                var entity = await _service.GetByIdAsync(id);
                if (entity is null) return NotFound(new { message = $"CostCenter {id} not found." });
                return Ok(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching cost center {Id}.", id);
                return StatusCode(500, new { message = "Failed to fetch cost center.", error = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Finance")]  // ← ADD — Auditor sirf read kar sakta
        public async Task<ActionResult<CostCenter>> Create([FromBody] CostCenterCreateDto dto)
        {
            try
            {
                var entity = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = entity.CostCenterID }, entity);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating cost center.");
                return StatusCode(500, new { message = "Failed to create cost center.", error = ex.Message });
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Finance")]  // ← ADD
        public async Task<IActionResult> Update(Guid id, [FromBody] CostCenterUpdateDto dto)
        {
            try
            {
                var ok = await _service.UpdateAsync(id, dto);
                if (!ok) return NotFound(new { message = $"CostCenter {id} not found." });
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cost center {Id}.", id);
                return StatusCode(500, new { message = "Failed to update cost center.", error = ex.Message });
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]  
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var ok = await _service.DeleteAsync(id);
                if (!ok) return NotFound(new { message = $"CostCenter {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting cost center {Id}.", id);
                return StatusCode(500, new { message = "Failed to delete cost center.", error = ex.Message });
            }
        }
    }
}