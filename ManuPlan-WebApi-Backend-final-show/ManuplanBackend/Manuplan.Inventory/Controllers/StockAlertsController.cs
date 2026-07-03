using Microsoft.AspNetCore.Mvc;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Services;
using Microsoft.AspNetCore.Authorization;

namespace ManuPlan.Inventory.Controllers;

[ApiController]
[Route("api/v1/stock-alerts")]
[Authorize]
public class StockAlertsController : ControllerBase
{
    private readonly IStockAlertService _service;
    private readonly ILogger<StockAlertsController> _logger;

    public StockAlertsController(IStockAlertService service, ILogger<StockAlertsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Planner,Material,Supervisor")]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery] Guid? productId,
        [FromQuery] int? locationId,
        [FromQuery] string? alertType)
    {
        try
        {
            IEnumerable<StockAlertDto> result;

            if (!string.IsNullOrEmpty(status))
                result = await _service.GetByStatusAsync(status);
            else if (productId.HasValue && !string.IsNullOrEmpty(alertType))
                result = await _service.GetByProductAndTypeAsync(productId.Value, alertType);
            else if (productId.HasValue)
                result = await _service.GetByProductAsync(productId.Value);
            else if (locationId.HasValue)
                result = await _service.GetByLocationAsync(locationId.Value);
            else
                result = await _service.GetActiveAlertsAsync();

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving stock alerts");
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
    public async Task<IActionResult> GetActiveAlerts()
    {
        try
        {
            var result = await _service.GetActiveAlertsAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active stock alerts");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Planner,Material,Supervisor")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                return NotFound(new { success = false, message = "Stock alert not found" });

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving stock alert");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Planner")]
    public async Task<IActionResult> Create([FromBody] CreateStockAlertDto dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.AlertID }, new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating stock alert");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Planner,Material")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateStockAlertDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                return NotFound(new { success = false, message = "Stock alert not found" });

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating stock alert");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,Material")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var success = await _service.DeleteAsync(id);
            if (!success)
                return NotFound(new { success = false, message = "Stock alert not found" });

            return Ok(new { success = true, message = "Stock alert deleted successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting stock alert");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPost("check-and-resolve")]
    [Authorize(Roles = "Admin,Planner")]
    public async Task<IActionResult> CheckAndResolveAlerts(
        [FromQuery] Guid productId,
        [FromQuery] string lotBatch,
        [FromQuery] int locationId)
    {
        try
        {
            await _service.CheckAndResolveAlertsAsync(productId, lotBatch, locationId);
            return Ok(new { success = true, message = "Alerts checked and resolved" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking and resolving alerts");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }
}
