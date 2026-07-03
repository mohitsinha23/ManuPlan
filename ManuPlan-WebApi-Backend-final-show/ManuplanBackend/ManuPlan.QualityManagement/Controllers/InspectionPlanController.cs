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
public class InspectionPlanController : ControllerBase
{
    private readonly IInspectionPlanService _service;

    public InspectionPlanController(IInspectionPlanService service)
    {
        _service = service;
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Quality,Supervisor,Operator,Auditor")]  // ← ADD
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var result = await _service.GetAllAsync();
            return Ok(ApiResponse<object>.SuccessResponse(result, "Inspection plans fetched successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Quality,Supervisor,Operator,Auditor")]  // ← ADD
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var result = await _service.GetByIdAsync(id);
            if (result is null)
                return NotFound(ApiResponse<object>.FailResponse($"InspectionPlan with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(result, "Inspection plan fetched successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Quality")]  // ← ADD — sirf Quality Engineer plan banata hai
    public async Task<IActionResult> Create([FromBody] CreateInspectionPlanDto dto)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.PlanID }, ApiResponse<object>.SuccessResponse(result, "Inspection plan created successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Quality")]  // ← ADD
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateInspectionPlanDto dto)
    {
        try
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _service.UpdateAsync(id, dto);
            if (result is null)
                return NotFound(ApiResponse<object>.FailResponse($"InspectionPlan with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(result, "Inspection plan updated successfully"));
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
                return NotFound(ApiResponse<object>.FailResponse($"InspectionPlan with ID {id} was not found."));
            return Ok(ApiResponse<object>.SuccessResponse(null, "Inspection plan deleted successfully"));
        }
        catch (Exception ex) { return Problem(detail: ex.Message, statusCode: 500); }
    }
}