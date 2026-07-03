using Microsoft.AspNetCore.Mvc;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Services;
using Microsoft.AspNetCore.Authorization;

namespace ManuPlan.Inventory.Controllers;

[ApiController]
[Route("api/v1/lot-thresholds")]
[Authorize]
public class LotThresholdsController : ControllerBase
{
    private readonly ILotThresholdService _service;
    private readonly ILogger<LotThresholdsController> _logger;

    public LotThresholdsController(ILotThresholdService service, ILogger<LotThresholdsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Planner,Material,Supervisor")]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? productId,
        [FromQuery] int? locationId)
    {
        try
        {
            IEnumerable<LotThresholdDto> result;

            if (productId.HasValue && locationId.HasValue)
                result = await _service.GetByProductAsync(productId.Value);
            else if (locationId.HasValue)
                result = await _service.GetByLocationAsync(locationId.Value);
            else if (productId.HasValue)
                result = await _service.GetByProductAsync(productId.Value);
            else
                result = await _service.GetAllAsync();

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving lot thresholds");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("active")]
    [Authorize(Roles = "Admin,Planner,Material,Supervisor")]
    public async Task<IActionResult> GetActiveThresholds()
    {
        try
        {
            var result = await _service.GetActiveThresholdsAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active lot thresholds");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Planner,Material,Supervisor")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                return NotFound(new { success = false, message = "Lot threshold not found" });

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving lot threshold");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("by-product-lot")]
    [Authorize(Roles = "Admin,Planner,Material,Supervisor")]
    public async Task<IActionResult> GetByProductAndLot(
        [FromQuery] Guid productId,
        [FromQuery] int locationId,
        [FromQuery] string lotBatch)
    {
        try
        {
            var result = await _service.GetByProductAndLotAsync(productId, locationId, lotBatch);
            if (result is null)
                return NotFound(new { success = false, message = "Lot threshold not found" });

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving lot threshold");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Planner,Material")]
    public async Task<IActionResult> Create([FromBody] CreateLotThresholdDto dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.ThresholdID }, new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating lot threshold");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Planner,Material")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateLotThresholdDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                return NotFound(new { success = false, message = "Lot threshold not found" });

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating lot threshold");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var success = await _service.DeleteAsync(id);
            if (!success)
                return NotFound(new { success = false, message = "Lot threshold not found" });

            return Ok(new { success = true, message = "Lot threshold deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting lot threshold");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }
}
