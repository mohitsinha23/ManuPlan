using Microsoft.AspNetCore.Mvc;
using ManuPlan.Inventory.Exceptions;
using ManuPlan.Inventory.Models;
using ManuPlan.Inventory.Services;
using Microsoft.AspNetCore.Authorization;

namespace ManuPlan.Inventory.Controllers;

[ApiController]
[Route("api/v1/inventory/movements")]
[Authorize]
public class MaterialMovementsController : ControllerBase
{
    private readonly IMaterialMovementService _service;
    private readonly ILogger<MaterialMovementsController> _logger;

    public MaterialMovementsController(IMaterialMovementService service, ILogger<MaterialMovementsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor,Quality,Operator")]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var result = await _service.GetAllAsync();
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all material movements");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("trace/{lotBatch}")]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Quality,Auditor")]
    public async Task<IActionResult> TraceByLotBatch(string lotBatch)
    {
        try
        {
            var result = await _service.GetByLotBatchAsync(lotBatch);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error tracing lot/batch {LotBatch}", lotBatch);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin,Planner,Supervisor,Material,Quality,Auditor")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                throw new NotFoundException($"Material movement with ID {id} was not found.");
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
            _logger.LogError(ex, "Error retrieving material movement with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }


    [HttpPost]
    [Authorize(Roles = "Admin,Material,Supervisor")]
    public async Task<IActionResult> Create([FromBody] CreateMaterialMovementDto dto)
    {
        try
        {
            if (dto.Quantity <= 0)
                throw new ValidationException("Quantity must be greater than zero.");
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.MoveID }, new { success = true, data = result });
        }
        catch (ValidationException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating material movement");
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }

    // Quality hold release → inform Quality, Supervisor, Admin (fire-and-forget).
    private Task SendHoldReleasedNotificationAsync(MaterialMovementDto mv, string token)
    {
        return Task.Run(async () =>
        {
            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                foreach (var role in new[] { "Quality", "Supervisor", "Admin" })
                {
                    var payload = new
                    {
                        targetRole = role,
                        entityID   = mv.LotBatch ?? string.Empty,
                        message    = $"Quality hold RELEASED for lot {mv.LotBatch}. " +
                                     $"The lot is now cleared and free for use.",
                        category   = "Quality",
                        severity   = "Info"
                    };
                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    await client.PostAsync("http://localhost:5000/manuplan/notifications/role", content);
                }
            }
            catch { /* fire-and-forget — release must never be blocked */ }
        });
    }

    [HttpPatch("{id:int}/reverse")]
    [Authorize(Roles = "Admin,Supervisor,Material,Quality")]
    public async Task<IActionResult> Reverse(int id)
    {
        try
        {
            var existing = await _service.GetByIdAsync(id);
            if (existing is null)
                throw new NotFoundException($"Material movement with ID {id} was not found.");
            if (existing.Status == Enums.MaterialMovementStatus.Reversed)
                throw new ConflictException($"Material movement with ID {id} is already reversed.");
            var result = await _service.ReverseAsync(id);

            // If a Quality Hold was just lifted → notify Quality, Supervisor, Admin.
            if (existing.Reason == Enums.MaterialMovementReason.QualityHold)
            {
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                _ = SendHoldReleasedNotificationAsync(existing, token);
            }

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
        catch (ConflictException ex)
        {
            return Problem(
                detail: ex.Message,
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflict"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reversing material movement with ID {Id}", id);
            return Problem(
                detail: "An unexpected error occurred.",
                instance: HttpContext.Request.Path,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error"
            );
        }
    }
}
