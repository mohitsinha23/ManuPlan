using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.MPSAndMRP.Controllers
{
    [ApiController]
    [Route("Planning/MPS/[action]")]
    [Authorize]  // ← ADD
    public class MPSController : ControllerBase
    {
        private readonly IMPSService _mpsService;

        public MPSController(IMPSService mpsService)
        {
            _mpsService = mpsService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetAll()
        {
            var result = await _mpsService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _mpsService.GetByIdAsync(id);
            if (result == null) return NotFound("RESOURCE_NOT_FOUND");
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Planner")]  // ← ADD — MPS sirf Planner banata hai
        public async Task<IActionResult> Create([FromBody] MPSRequestDTO dto)
        {
            var result = await _mpsService.CreateAsync(dto);
            return Ok(result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Planner")]  // ← ADD
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMPSDTO dto)
        {
            var result = await _mpsService.UpdateAsync(id, dto);
            if (result == null) return NotFound("RESOURCE_NOT_FOUND");
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]  // ← ADD — sirf Admin delete
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _mpsService.DeleteAsync(id);
            if (!result) return NotFound("RESOURCE_NOT_FOUND");
            return Ok("MPS Deleted Successfully!");
        }
    }
}