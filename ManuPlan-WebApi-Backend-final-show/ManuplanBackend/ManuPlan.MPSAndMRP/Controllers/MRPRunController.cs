using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.MPSAndMRP.Controllers
{
    [ApiController]
    [Route("Planning/MRP/[action]")]
    [Authorize]  // ← ADD
    public class MRPRunController : ControllerBase
    {
        private readonly IMRPRunService _mrpRunService;

        public MRPRunController(IMRPRunService mrpRunService)
        {
            _mrpRunService = mrpRunService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetAll()
        {
            var result = await _mrpRunService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _mrpRunService.GetByIdAsync(id);
            if (result == null) return NotFound("RESOURCE_NOT_FOUND");
            return Ok(result);
        }

        // MRP Run — heavy operation, sirf Planner kar sakta hai
        [HttpPost]
        [Authorize(Roles = "Admin,Planner")]  // ← ADD
        public async Task<IActionResult> RunMRP([FromBody] MRPRunRequestDTO dto)
        {
            var result = await _mrpRunService.RunMRPAsync(dto);
            return Ok(result);
        }
    }
}