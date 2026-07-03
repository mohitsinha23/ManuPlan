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
    public class ProductionCostsController : ControllerBase
    {
        private readonly IProductionCostService _service;
        private readonly ILogger<ProductionCostsController> _logger;

        public ProductionCostsController(IProductionCostService service, ILogger<ProductionCostsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Finance,Auditor")]  // ← ADD
        public async Task<ActionResult<IEnumerable<ProductionCost>>> GetAll([FromQuery] Guid? woid)
        {
            try
            {
                var result = await _service.GetAllAsync(woid);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching production costs.");
                return StatusCode(500, new { message = "Failed to fetch production costs.", error = ex.Message });
            }
        }

        [HttpGet("{id:guid}")]
        [Authorize(Roles = "Admin,Finance,Auditor")]  // ← ADD
       
        public async Task<ActionResult<ProductionCostResponseDto>> GetById(Guid id)
        {
            try
            {
                var entity = await _service.GetByIdEnrichedAsync(id);
                if (entity is null) return NotFound(new { message = $"ProductionCost {id} not found." });
                return Ok(entity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching production cost {Id}.", id);
                return StatusCode(500, new { message = "Failed to fetch production cost.", error = ex.Message });
            }
        }
        [HttpPost]
        [Authorize(Roles = "Admin,Finance")]
        public async Task<ActionResult<ProductionCost>> Create([FromBody] ProductionCostCreateDto dto)
        {
            try
            {
                var entity = await _service.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = entity.CostID }, entity);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Service unavailable during production cost creation.");
                return StatusCode(503, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating production cost.");
                return StatusCode(500, new { message = "Failed to create production cost.", error = ex.Message });
            }
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin,Finance")]  // ← ADD
        public async Task<IActionResult> Update(Guid id, [FromBody] ProductionCostUpdateDto dto)
        {
            try
            {
                var ok = await _service.UpdateAsync(id, dto);
                if (!ok) return NotFound(new { message = $"ProductionCost {id} not found." });
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating production cost {Id}.", id);
                return StatusCode(500, new { message = "Failed to update production cost.", error = ex.Message });
            }
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]  
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var ok = await _service.DeleteAsync(id);
                if (!ok) return NotFound(new { message = $"ProductionCost {id} not found." });
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting production cost {Id}.", id);
                return StatusCode(500, new { message = "Failed to delete production cost.", error = ex.Message });
            }
        }

        
        [HttpPost("calculate/{woid:guid}")]
        [Authorize(Roles = "Admin,Finance")]  // ← ADD
        public async Task<ActionResult<ProductionCost>> RecalculateForWorkOrder(
            Guid woid,
            [FromBody] RecalculateProductionCostDto dto)
        {
            try
            {
                var entity = await _service.RecalculateForWorkOrderAsync(woid, dto);
                return CreatedAtAction(nameof(GetById), new { id = entity.CostID }, entity);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recalculating production cost for WOID {Woid}.", woid);
                return StatusCode(500, new { message = "Failed to recalculate production cost.", error = ex.Message });
            }
        }

        // ============================================================
        // Auto-Calculate Cost from upstream modules (Inventory + WE)
        // POST /api/costing/productioncosts/auto-calculate/{woid}
        // Body: { MaterialUnitCost, LaborCostPerUnit, OverheadCostPerUnit }
        // ============================================================
        [HttpPost("auto-calculate/{woid:guid}")]
        [Authorize(Roles = "Admin,Finance")]
        public async Task<ActionResult<AutoCalculateResultDto>> AutoCalculate(
            Guid woid,
            [FromBody] AutoCalculateProductionCostDto dto)
        {
            try
            {
                var result = await _service.AutoCalculateAsync(woid, dto);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error auto-calculating cost for WO {WOID}", woid);
                return StatusCode(500, new { message = "Failed to auto-calculate cost.", error = ex.Message });
            }
        }

        // ============================================================
        // Set Sale Price + Units Produced on the latest cost record
        // POST /api/costing/productioncosts/{woid}/sale-price
        // ============================================================
        [HttpPost("{woid:guid}/sale-price")]
        [Authorize(Roles = "Admin,Finance")]
        public async Task<IActionResult> SetSalePrice(Guid woid, [FromBody] SetSalePriceDto dto)
        {
            try
            {
                var ok = await _service.SetSalePriceAsync(woid, dto);
                if (!ok) return NotFound(new { message = $"No cost record found for WO {woid}." });
                return Ok(new { message = "Sale price updated.", woid, dto.SalePrice, dto.UnitsProduced });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error setting sale price for WO {WOID}.", woid);
                return StatusCode(500, new { message = "Failed to set sale price.", error = ex.Message });
            }
        }

        // ============================================================
        // Compute profit for a Work Order
        // GET /api/costing/productioncosts/{woid}/profit?salePrice=<optional override>
        // ============================================================
        [HttpGet("{woid:guid}/profit")]
        [Authorize(Roles = "Admin,Finance,Auditor")]
        public async Task<ActionResult<ProfitDto>> GetProfit(
            Guid woid,
            [FromQuery] decimal? salePrice = null)
        {
            try
            {
                var result = await _service.GetProfitAsync(woid, salePrice);
                if (result is null) return NotFound(new { message = $"No cost record found for WO {woid}." });
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error computing profit for WO {WOID}.", woid);
                return StatusCode(500, new { message = "Failed to compute profit.", error = ex.Message });
            }
        }
    }
}