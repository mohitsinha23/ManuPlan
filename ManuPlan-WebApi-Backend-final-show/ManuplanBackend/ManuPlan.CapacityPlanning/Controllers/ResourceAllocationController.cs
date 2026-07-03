using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.CapacityPlanning.Controllers
{
    [ApiController]
    [Route("CapacityPlanning/ResourceAllocation/[action]")]
    [Authorize]  // ← ADD
    public class ResourceAllocationController : ControllerBase
    {
        private readonly IResourceAllocationService _allocationService;

        public ResourceAllocationController(IResourceAllocationService allocationService)
        {
            _allocationService = allocationService;
        }

        [HttpGet("{workCenterId}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Maintenance")]  // ← ADD
        public async Task<IActionResult> GetByWorkCenter(Guid workCenterId)
        {
            var result = await _allocationService.GetByWorkCenterAsync(workCenterId);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Maintenance")]  // ← ADD
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _allocationService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Planner,Supervisor")]  // ← ADD
        public async Task<IActionResult> Create([FromBody] ResourceAllocationRequestDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _allocationService.CreateAsync(dto);
            return Ok(result);
        }

        [HttpPatch("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor")]  // ← ADD
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateAllocationStatusDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _allocationService.UpdateStatusAsync(id, dto);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]  // ← ADD — sirf Admin delete
        public async Task<IActionResult> Delete(Guid id)
        {
            await _allocationService.DeleteAsync(id);
            return Ok(new { message = "Resource allocation deleted successfully." });
        }
    }
}