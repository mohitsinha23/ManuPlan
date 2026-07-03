using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;
using ManuPlan.QualityManagement.Helpers;
using ManuPlan.QualityManagement.Models;
using ManuPlan.QualityManagement.Services;

namespace ManuPlan.QualityManagement.Controllers;

[ApiController]
[Route("api/quality/[controller]")]
[Produces("application/json")]
[Authorize]  // ← ADD
public class InspectionResultController : ControllerBase
{
    private readonly IInspectionResultService _service;

    public InspectionResultController(IInspectionResultService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Quality,Supervisor,Auditor,Finance,Operator")]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var result = await _service.GetAllAsync();
            return Ok(ApiResponse<object>.SuccessResponse(result, "Inspection results fetched successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Quality,Supervisor,Auditor,Finance,Operator")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                return NotFound(ApiResponse<object>.FailResponse($"InspectionResult with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(result, "Inspection result fetched successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    // Result record karna — Quality Engineer aur Operator dono kar sakte hain
    [HttpPost]
    [Authorize(Roles = "Admin,Quality,Operator")]  // ← ADD
    public async Task<IActionResult> Create([FromBody] CreateInspectionResultDto dto)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _service.CreateAsync(dto);

            // Capture token NOW (request thread) — Request is disposed once we return.
            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

            // Fire-and-forget: EVERY result → notify Admin, Planner, Supervisor, Operator, Material
            _ = SendInspectionResultNotificationAsync(result.ResultID, dto, token);

            // Fire-and-forget: on FAIL verdict → extra critical alert to Quality + Supervisor + Admin
            if (dto.Verdict.ToString() == "Fail")
            {
                _ = SendInspectionFailNotificationAsync(result.ResultID, dto, token);
            }

            return CreatedAtAction(nameof(GetById), new { id = result.ResultID }, ApiResponse<object>.SuccessResponse(result, "Inspection result created successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    // Every inspection result (Pass or Fail) → inform the wider production circle.
    private Task SendInspectionResultNotificationAsync(Guid resultId, CreateInspectionResultDto dto, string token)
    {
        return Task.Run(async () =>
        {
            try
            {
                var shortId = resultId.ToString().Replace("-", "").ToUpper()[..6];
                var verdict = dto.Verdict.ToString();
                var lot     = string.IsNullOrWhiteSpace(dto.SampleID) ? "—" : dto.SampleID;
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                foreach (var role in new[] { "Admin", "Planner", "Supervisor", "Operator", "Material" })
                {
                    var payload = new
                    {
                        targetRole = role,
                        entityID   = resultId.ToString(),
                        message    = $"Inspection result recorded [{shortId}] — Verdict: {verdict}, lot {lot}.",
                        category   = "Quality",
                        severity   = verdict == "Fail" ? "Warning" : "Info"
                    };
                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    await client.PostAsync("http://localhost:5000/manuplan/notifications/role", content);
                }
            }
            catch { /* fire-and-forget — inspection result must never be blocked */ }
        });
    }

    private Task SendInspectionFailNotificationAsync(Guid resultId, CreateInspectionResultDto dto, string token)
    {
        return Task.Run(async () =>
        {
            try
            {
                var shortId = resultId.ToString().Replace("-", "").ToUpper()[..6];
                var lot     = string.IsNullOrWhiteSpace(dto.SampleID) ? "—" : dto.SampleID;
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                foreach (var role in new[] { "Quality", "Supervisor", "Admin" })
                {
                    var payload = new
                    {
                        targetRole = role,
                        entityID   = resultId.ToString(),
                        message    = $"Inspection FAILED [{shortId}] — lot {lot}. " +
                                     $"A Non-Conformance was raised and a quality hold placed. Please review.",
                        category   = "Quality",
                        severity   = "Critical"
                    };
                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    await client.PostAsync("http://localhost:5000/manuplan/notifications/role", content);
                }
            }
            catch { /* fire-and-forget — inspection result must never be blocked */ }
        });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Quality,Operator")] // ← ADD
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateInspectionResultDto dto)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                return NotFound(ApiResponse<object>.FailResponse($"InspectionResult with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(result, "Inspection result updated successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]  // ← ADD
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var deleted = await _service.DeleteAsync(id);
            if (!deleted)
                return NotFound(ApiResponse<object>.FailResponse($"InspectionResult with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(null, "Inspection result deleted successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    // ============================================================
    // Called by WorkExecution when a Work Order is marked Completed.
    // Auto-creates a Pending InspectionResult for the product's active plan.
    // Internal service-to-service call.
    // ============================================================
    [HttpPost("wo-trigger")]
    [Authorize(Roles = "Admin,Quality,Supervisor,Material")]
    public async Task<IActionResult> WOTrigger([FromBody] WOTriggerDto dto)
    {
        try
        {
            if (dto.WOID == Guid.Empty || dto.ProductID == Guid.Empty)
                return BadRequest(ApiResponse<object>.FailResponse("WOID and ProductID are required."));

            var result = await _service.TriggerOnWOCompleteAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(result, result.Message));
        }
        catch (Exception ex)
        {
            return Problem(detail: ex.Message, statusCode: 500);
        }
    }
}