using System.Security.Claims;
using ManuPlan.Inventory.Exceptions;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.Inventory.Controllers;

[ApiController]
[Route("api/v1/inventory/cycle-counts")]
[Authorize]
public class CycleCountsController : ControllerBase
{
    private readonly ICycleCountService _service;
    private readonly ILogger<CycleCountsController> _logger;

    public CycleCountsController(ICycleCountService service, ILogger<CycleCountsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]
    public async Task<IActionResult> GetAll([FromQuery] int? locationId)
    {
        try
        {
            IEnumerable<CycleCountDto> result;
            if (locationId.HasValue)
                result = await _service.GetByLocationAsync(locationId.Value);
            else
                result = await _service.GetAllAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving cycle counts");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]  // ← ADD

    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                throw new NotFoundException($"Cycle count with ID {id} was not found.");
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
            _logger.LogError(ex, "Error retrieving Cycle count with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Material,Supervisor")]  // ← ADD

    public async Task<IActionResult> Create([FromBody] CreateCycleCountDto dto)
    {
        try
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdClaim, out var userId))
                dto.PerformedByFK = userId;

            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.CountID }, new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating cycle count");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpPatch("{id:int}")]
    [Authorize(Roles = "Admin,Supervisor")]  // Material can create but never edit — segregation of duties
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCycleCountDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                throw new NotFoundException($"Cycle count with ID {id} was not found.");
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
            _logger.LogError(ex, "Error updating Cycle count with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    // Supervisor closes out a Pending discrepancy. Admin sees the count but cannot resolve.
    [HttpPost("{id:int}/resolve")]
    [Authorize(Roles = "Supervisor")]
    public async Task<IActionResult> Resolve(int id, [FromBody] ResolveCycleCountDto dto)
    {
        try
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdClaim, out var supervisorId))
                return Problem(
                    detail: "Could not identify the supervisor from the auth token.",
                    instance: HttpContext.Request.Path,
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Unauthorized");

            var result = await _service.ResolveAsync(id, dto, supervisorId);
            if (result is null)
                throw new NotFoundException($"Cycle count with ID {id} was not found.");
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
        catch (ArgumentException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Bad Request"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resolving Cycle count with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }
}
