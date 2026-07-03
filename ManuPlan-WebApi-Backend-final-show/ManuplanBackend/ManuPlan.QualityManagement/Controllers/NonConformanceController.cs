using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ManuPlan.QualityManagement.Helpers;
using ManuPlan.QualityManagement.Models;
using ManuPlan.QualityManagement.Services;

namespace ManuPlan.QualityManagement.Controllers;

[ApiController]
[Route("api/quality/[controller]")]
[Produces("application/json")]
[Authorize]  // ← ADD
public class NonConformanceController : ControllerBase
{
    private readonly INonConformanceService _service;

    public NonConformanceController(INonConformanceService service)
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
            return Ok(ApiResponse<object>.SuccessResponse(result, "Non-conformances fetched successfully"));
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
                return NotFound(ApiResponse<object>.FailResponse($"NonConformance with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(result, "Non-conformance fetched successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    // NC create — Quality aur Supervisor floor pe detect karte hain
    [HttpPost]
    [Authorize(Roles = "Admin,Quality,Supervisor,Operator")]
    public async Task<IActionResult> Create([FromBody] CreateNonConformanceDto dto)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _service.CreateAsync(dto);

            // Fire-and-forget: assign task to Quality team + notify stakeholders
            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            _ = SendNCTaskAsync(result.NCID, dto, token);
            _ = SendNCNotificationAsync(result.NCID, dto, token);

            return CreatedAtAction(nameof(GetById), new { id = result.NCID }, ApiResponse<object>.SuccessResponse(result, "Non-conformance created successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    // NC resolve/close — sirf Quality Engineer aur Admin
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Quality,Supervisor")]  // ← ADD
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateNonConformanceDto dto)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                return NotFound(ApiResponse<object>.FailResponse($"NonConformance with ID {id} was not found."));

            // On Resolve/Close → tell Material the lot can now be released from quality hold.
            var status = result.Status.ToString();
            if (status is "Closed" or "Resolved")
            {
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                _ = SendNCResolvedNotificationAsync(result, token);
            }

            return Ok(ApiResponse<object>.SuccessResponse(result, "Non-conformance updated successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.FailResponse(ex.Message));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var deleted = await _service.DeleteAsync(id);
            if (!deleted)
                return NotFound(ApiResponse<object>.FailResponse($"NonConformance with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(null, "Non-conformance deleted successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    private Task SendNCNotificationAsync(Guid ncId, CreateNonConformanceDto dto, string token)
    {
        return Task.Run(async () =>
        {
            try
            {
                var shortId  = ncId.ToString().Replace("-", "").ToUpper()[..6];
                var severity = dto.Severity.ToString() == "Critical" ? "Critical" : "Warning";
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                foreach (var role in new[] { "Quality", "Supervisor", "Admin", "Material" })
                {
                    var payload = new
                    {
                        targetRole = role,
                        entityID   = ncId.ToString(),
                        message    = $"Non-Conformance [NC-{shortId}] raised. Severity: {dto.Severity}. " +
                                     $"{dto.Description}. Please review and disposition.",
                        category   = "Quality",
                        severity
                    };
                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    await client.PostAsync("http://localhost:5000/manuplan/notifications/role", content);
                }
            }
            catch { /* fire-and-forget — NC creation must never be blocked */ }
        });
    }

    // NC closed/resolved → notify Material (+ Supervisor/Admin) so they can lift the quality hold.
    private Task SendNCResolvedNotificationAsync(NonConformanceDto nc, string token)
    {
        return Task.Run(async () =>
        {
            try
            {
                var shortId     = nc.NCID.ToString().Replace("-", "").ToUpper()[..6];
                var disposition = nc.Disposition?.ToString() ?? "N/A";
                var status      = nc.Status.ToString();

                // Recover the held lot from CAPAJSON (stored when the NC was auto-created)
                var lot = "—";
                try
                {
                    if (!string.IsNullOrWhiteSpace(nc.CAPAJSON))
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(nc.CAPAJSON);
                        if (doc.RootElement.TryGetProperty("lotBatch", out var l))
                            lot = l.GetString() ?? "—";
                    }
                }
                catch { /* CAPAJSON may be empty/non-JSON for manually-created NCs */ }

                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                foreach (var role in new[] { "Material", "Supervisor", "Admin" })
                {
                    var payload = new
                    {
                        targetRole = role,
                        entityID   = nc.NCID.ToString(),
                        message    = $"Non-Conformance [NC-{shortId}] has been {status} " +
                                     $"(disposition: {disposition}). Lot {lot} can now be released " +
                                     $"from quality hold — please review and lift the hold.",
                        category   = "Quality",
                        severity   = "Info"
                    };
                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    await client.PostAsync("http://localhost:5000/manuplan/notifications/role", content);
                }
            }
            catch { /* fire-and-forget — NC update must never be blocked */ }
        });
    }

    private Task SendNCTaskAsync(Guid ncId, CreateNonConformanceDto dto, string token)
    {
        return Task.Run(async () =>
        {
            try
            {
                var shortId  = ncId.ToString().Replace("-", "").ToUpper()[..6];
                var priority = dto.Severity.ToString() == "Critical" ? "Critical" : "High";
                var payload  = new
                {
                    targetRole   = "Quality",
                    assignedByID = Guid.Empty,
                    title        = $"Review and close Non-Conformance NC-{shortId}",
                    description  = $"New NC raised: {dto.Description}. Severity: {dto.Severity}. Please investigate and close.",
                    entityID     = ncId.ToString(),
                    entityType   = "NonConformance",
                    priority,
                    category     = "Quality",
                    dueDate      = (DateTime?)null
                };
                using var client  = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                var content = new StringContent(
                    json, System.Text.Encoding.UTF8, "application/json");
                await client.PostAsync("http://localhost:5000/manuplan/tasks/role", content);
            }
            catch { /* fire-and-forget — NC creation must never be blocked */ }
        });
    }
}