using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;
using ManuPlan.Maintenance.Exceptions;
using ManuPlan.Maintenance.Models;
using ManuPlan.Maintenance.Services;

namespace ManuPlan.Maintenance.Controllers;

[ApiController]
[Route("api/v1/maintenance/work-orders")]
[Authorize]  // ← ADD
public class MaintenanceWOsController : ControllerBase
{
    private readonly IMaintenanceWOService _service;
    private readonly ILogger<MaintenanceWOsController> _logger;

    public MaintenanceWOsController(IMaintenanceWOService service, ILogger<MaintenanceWOsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Maintenance,Supervisor,Planner")]  // ← ADD
    public async Task<IActionResult> GetAll([FromQuery] int? maintId, [FromQuery] Guid? workCenterId)
    {
        try
        {
            IEnumerable<MaintenanceWODto> result;
            if (maintId.HasValue)
                result = await _service.GetByPlanAsync(maintId.Value);
            else if (workCenterId.HasValue)
                result = await _service.GetByWorkCenterAsync(workCenterId.Value);
            else
                result = await _service.GetAllAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving maintenance work orders");
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    
    [HttpGet("breakdowns")]
    [Authorize(Roles = "Admin,Maintenance,Supervisor,Planner")]  // ← ADD
    public async Task<IActionResult> GetBreakdowns()
    {
        try
        {
            var result = await _service.GetBreakdownsAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving breakdown work orders");
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    
    [HttpGet("mttr-mtbf/{workCenterId:guid}")]
    [Authorize(Roles = "Admin,Maintenance,Supervisor,Planner,Finance,Auditor")]  // ← ADD
    public async Task<IActionResult> GetMttrMtbf(Guid workCenterId)
    {
        try
        {
            var result = await _service.GetMttrMtbfAsync(workCenterId);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating MTTR/MTBF for WorkCenter {WorkCenterId}", workCenterId);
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
                throw new NotFoundException($"MaintenanceWO with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(detail: ex.Message, instance: HttpContext.Request.Path, statusCode: 404, title: "Not Found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving MaintenanceWO with ID {Id}", id);
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    
    [HttpPost]
    [Authorize(Roles = "Admin,Maintenance,Supervisor")]  // ← ADD
    public async Task<IActionResult> Create([FromBody] CreateMaintenanceWODto dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);

            // Capture token NOW (request thread) — Request disposed after we return.
            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            // Fire-and-forget: work center under maintenance → notify the affected roles.
            _ = SendMaintenanceNotificationAsync(result, token);

            return CreatedAtAction(nameof(GetById), new { id = result.MWOID }, new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating maintenance work order");
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    // ─── Private: notify roles when a work center is placed under maintenance ───
    private Task SendMaintenanceNotificationAsync(MaintenanceWODto mwo, string token)
    {
        return Task.Run(async () =>
        {
            try
            {
                var shortWC = mwo.WorkCenterID.ToString().Replace("-", "").ToUpper()[..6];
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                foreach (var role in new[] { "Supervisor", "Planner", "Admin", "Maintenance", "Operator" })
                {
                    var payload = new
                    {
                        targetRole = role,
                        entityID   = mwo.WorkCenterID.ToString(),
                        message    = $"WorkCenter [WC-{shortWC}] is under MAINTENANCE (MWO-{mwo.MWOID}). " +
                                     $"Status: {mwo.Status}. Production on this work center may be affected.",
                        category   = "Maintenance",
                        severity   = "Warning"
                    };
                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    await client.PostAsync("http://localhost:5000/manuplan/notifications/role", content);
                }

                _logger.LogInformation(
                    "Maintenance notification sent for WorkCenter {WorkCenterID} (MWO-{MWOID})",
                    mwo.WorkCenterID, mwo.MWOID);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Maintenance notification failed for WorkCenter {WorkCenterID}. Main flow unaffected.",
                    mwo.WorkCenterID);
            }
        });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Maintenance,Supervisor")] // ← ADD
    public async Task<IActionResult> Update(int id, [FromBody] UpdateMaintenanceWODto dto)
    {
        try
        {
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                throw new NotFoundException($"MaintenanceWO with ID {id} was not found.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(detail: ex.Message, instance: HttpContext.Request.Path, statusCode: 404, title: "Not Found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating MaintenanceWO with ID {Id}", id);
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }

    
    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = "Admin,Maintenance,Supervisor")]  // ← ADD
    public async Task<IActionResult> Complete(int id)
    {
        try
        {
            var result = await _service.CompleteAsync(id);
            if (result is null)
                throw new NotFoundException($"MaintenanceWO with ID {id} was not found or is already completed.");
            return Ok(new { success = true, data = result });
        }
        catch (NotFoundException ex)
        {
            return Problem(detail: ex.Message, instance: HttpContext.Request.Path, statusCode: 404, title: "Not Found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing MaintenanceWO with ID {Id}", id);
            return Problem(detail: "An unexpected error occurred.", instance: HttpContext.Request.Path, statusCode: 500, title: "Internal Server Error");
        }
    }
}