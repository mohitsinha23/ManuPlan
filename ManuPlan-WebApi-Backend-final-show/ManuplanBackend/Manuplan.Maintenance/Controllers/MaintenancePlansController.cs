using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;
using ManuPlan.Maintenance.Exceptions;
using ManuPlan.Maintenance.Models;
using ManuPlan.Maintenance.Services;

namespace ManuPlan.Maintenance.Controllers;

[ApiController]
[Route("api/v1/maintenance/plans")]
[Authorize]  // ← ADD
public class MaintenancePlansController : ControllerBase
{
    private readonly IMaintenancePlanService _service;
    private readonly ILogger<MaintenancePlansController> _logger;

    public MaintenancePlansController(IMaintenancePlanService service, ILogger<MaintenancePlansController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Maintenance,Supervisor,Planner")]  // ← ADD
    public async Task<IActionResult> GetAll([FromQuery] Guid? workCenterId)
    {
        try
        {
            IEnumerable<MaintenancePlanDto> result;
            if (workCenterId.HasValue)
                result = await _service.GetByWorkCenterAsync(workCenterId.Value);
            else
                result = await _service.GetAllAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving maintenance plans");
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    // Overdue plans — Supervisor aur Planner ko bhi dekhna chahiye
    [HttpGet("overdue")]
    [Authorize(Roles = "Admin,Maintenance,Supervisor,Planner")]  // ← ADD
    public async Task<IActionResult> GetOverdue()
    {
        try
        {
            var result = await _service.GetOverdueAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving overdue maintenance plans");
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Maintenance,Supervisor,Planner")]  // ← ADD
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                throw new NotFoundException($"MaintenancePlan with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(detail: ex.Message, instance: HttpContext.Request.Path, statusCode: 404, title: "Not Found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving MaintenancePlan with ID {Id}", id);
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    // Create/Update — sirf Maintenance aur Admin ka kaam
    [HttpPost]
    [Authorize(Roles = "Admin,Maintenance")]  // ← ADD
    public async Task<IActionResult> Create([FromBody] CreateMaintenancePlanDto dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.MaintID }, new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating maintenance plan");
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Maintenance")]  // ← ADD
    public async Task<IActionResult> Update(int id, [FromBody] UpdateMaintenancePlanDto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                throw new NotFoundException($"MaintenancePlan with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(detail: ex.Message, instance: HttpContext.Request.Path, statusCode: 404, title: "Not Found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating MaintenancePlan with ID {Id}", id);
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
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
                throw new NotFoundException($"MaintenancePlan with ID {id} was not found.");
            return Ok(new { success = true, data = (object?)null });
        }
        catch (NotFoundException ex)
        {
            return Problem(detail: ex.Message, instance: HttpContext.Request.Path, statusCode: 404, title: "Not Found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting MaintenancePlan with ID {Id}", id);
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }
}