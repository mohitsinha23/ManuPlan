using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Services;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.CSFR.Controllers
{
    [ApiController]
    [Route("api/costing/[controller]")]
    [Authorize]  // ← ADD
    public class ScrapRecordsController : ControllerBase
    {
        private readonly IScrapRecordService _service;
        private readonly ILogger<ScrapRecordsController> _logger;

        public ScrapRecordsController(IScrapRecordService service, ILogger<ScrapRecordsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        
        [HttpGet]
        [Authorize(Roles = "Admin,Finance,Auditor,Supervisor,Quality,Operator")]  // ← ADD
        public async Task<ActionResult<IEnumerable<ScrapRecord>>> GetAll(
            [FromQuery] Guid? woid,
            [FromQuery] Guid? productId,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            try
            {
                var result = await _service.GetAllAsync(woid, productId, from, to);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching scrap records.");
                return StatusCode(500, new { message = "Failed to fetch scrap records.", error = ex.Message });
            }
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Finance,Auditor,Supervisor,Quality,Operator")]  // ← ADD
      
        public async Task<ActionResult<ScrapRecordResponseDto>> GetById(Guid id)
        {
            try
            {
                var entity = await _service.GetByIdEnrichedAsync(id);
                if (entity is null) return NotFound(new { message = $"ScrapRecord {id} not found." });
                return Ok(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching scrap record {Id}.", id);
                return StatusCode(500, new { message = "Failed to fetch scrap record.", error = ex.Message });
            }
        }


        [HttpPost]
        [Authorize(Roles = "Admin,Finance,Supervisor,Operator")]  // ← ADD
        public async Task<ActionResult<ScrapRecord>> Create([FromBody] ScrapRecordCreateDto dto)
        {
            try
            {
                var entity = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = entity.ScrapID }, entity);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating scrap record.");
                return StatusCode(500, new { message = "Failed to create scrap record.", error = ex.Message });
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Finance,Supervisor")]  // ← ADD
        public async Task<IActionResult> Update(Guid id, [FromBody] ScrapRecordUpdateDto dto)
        {
            try
            {
                var ok = await _service.UpdateAsync(id, dto);
                if (!ok) return NotFound(new { message = $"ScrapRecord {id} not found." });
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating scrap record {Id}.", id);
                return StatusCode(500, new { message = "Failed to update scrap record.", error = ex.Message });
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")] 
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var ok = await _service.DeleteAsync(id);
                if (!ok) return NotFound(new { message = $"ScrapRecord {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting scrap record {Id}.", id);
                return StatusCode(500, new { message = "Failed to delete scrap record.", error = ex.Message });
            }
        }

        
        [HttpGet("summary/by-product")]
        [Authorize(Roles = "Admin,Finance,Auditor,Supervisor,Quality")]  // ← ADD
        public async Task<ActionResult<IEnumerable<ScrapSummaryDto>>> SummaryByProduct(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            try
            {
                var summary = await _service.GetSummaryByProductAsync(from, to);
                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching scrap summary by product.");
                return StatusCode(500, new { message = "Failed to fetch scrap summary.", error = ex.Message });
            }
        }

        [HttpGet("summary/by-reason")]
        [Authorize(Roles = "Admin,Finance,Auditor,Supervisor,Quality")]  // ← ADD
        public async Task<ActionResult<IEnumerable<ScrapReasonSummaryDto>>> SummaryByReason(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            try
            {
                var summary = await _service.GetSummaryByReasonAsync(from, to);
                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching scrap summary by reason.");
                return StatusCode(500, new { message = "Failed to fetch scrap summary.", error = ex.Message });
            }
        }
    }
}