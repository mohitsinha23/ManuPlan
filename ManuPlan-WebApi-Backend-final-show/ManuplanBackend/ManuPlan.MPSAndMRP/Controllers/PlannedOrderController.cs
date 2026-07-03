using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.MPSAndMRP.Controllers
{
    [ApiController]
    [Route("Planning/PlannedOrder/[action]")]
    [Authorize]  // ← ADD
    public class PlannedOrderController : ControllerBase
    {
        private readonly IPlannedOrderService _plannedOrderService;

        public PlannedOrderController(IPlannedOrderService plannedOrderService)
        {
            _plannedOrderService = plannedOrderService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetAll()
        {
            var result = await _plannedOrderService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _plannedOrderService.GetByIdAsync(id);
            if (result == null) return NotFound("RESOURCE_NOT_FOUND");
            return Ok(result);
        }

        [HttpGet("{runId}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetByRunId(Guid runId)
        {
            var result = await _plannedOrderService.GetByRunIdAsync(runId);
            return Ok(result);
        }

        // Status update — Planner aur Supervisor kar sakte hain
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor")]  // ← ADD
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdatePlannedOrderDTO dto)
        {
            var result = await _plannedOrderService.UpdateStatusAsync(id, dto);
            if (result == null) return NotFound("RESOURCE_NOT_FOUND");
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Planner")]  // ← ADD — sirf Admin delete
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _plannedOrderService.DeleteAsync(id);
            if (!result) return NotFound("RESOURCE_NOT_FOUND");
            return Ok("Planned Order Deleted Successfully!");
        }
    }
}