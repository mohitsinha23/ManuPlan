using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.CapacityPlanning.Controllers
{
    [ApiController]
    [Route("CapacityPlanning/WorkCenter/[action]")]
    [Authorize]  // ← ADD
    public class WorkCenterController : ControllerBase
    {
        private readonly IWorkCenterService _workCenterService;

        public WorkCenterController(IWorkCenterService workCenterService)
        {
            _workCenterService = workCenterService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Planner,Supervisor,Maintenance,Operator")]  // ← ADD
        public async Task<IActionResult> GetAll()
        {
            var result = await _workCenterService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Maintenance")]  // ← ADD
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _workCenterService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Planner")]  // ← ADD
        public async Task<IActionResult> Create([FromBody] WorkCenterRequestDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _workCenterService.CreateAsync(dto);
            return Ok(result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Planner")]  // ← ADD
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateWorkCenterDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _workCenterService.UpdateAsync(id, dto);
            return Ok(result);
        }

        [HttpPatch("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Maintenance")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateWorkCenterStatusDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _workCenterService.UpdateStatusAsync(id, dto);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]  // ← ADD — sirf Admin delete
        public async Task<IActionResult> Delete(Guid id)
        {
            await _workCenterService.DeleteAsync(id);
            return Ok(new { message = "Work center deleted successfully." });
        }

        [HttpGet]
        [Authorize(Roles = "Admin, Planner, Supervisor")]
        public async Task<IActionResult> GetLoads()
        {
            var result = await _workCenterService.GetWorkCenterLoadsAsync();
            return Ok(result);
        }
    }
}