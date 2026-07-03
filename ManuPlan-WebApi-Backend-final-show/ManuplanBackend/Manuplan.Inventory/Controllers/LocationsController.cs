using Microsoft.AspNetCore.Mvc;
using ManuPlan.Inventory.Exceptions;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Services;
using Microsoft.AspNetCore.Authorization;

namespace ManuPlan.Inventory.Controllers;

[ApiController]
[Route("api/v1/inventory/locations")]
[Authorize]
public class LocationsController : ControllerBase
{
    private readonly ILocationService _service;
    private readonly ILogger<LocationsController> _logger;

    public LocationsController(ILocationService service, ILogger<LocationsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var result = await _service.GetAllAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all locations");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                throw new NotFoundException($"Location with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving Location with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Material")]
    public async Task<IActionResult> Create([FromBody] CreateLocationDto dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.LocationID }, new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating location");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Material")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateLocationDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                throw new NotFoundException($"Location with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating Location with ID {Id}", id);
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
            var deleted = await _service.DeleteAsync(id);
            if (!deleted)
                throw new NotFoundException($"Location with ID {id} was not found.");
            return Ok(new { success = true, data = (object?)null });
        }
        catch (NotFoundException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status404NotFound,
                title: "Not Found"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting Location with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }
}
