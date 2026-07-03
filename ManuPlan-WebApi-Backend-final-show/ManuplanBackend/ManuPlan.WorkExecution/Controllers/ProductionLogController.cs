using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.WorkExecution.Controllers
{
    [ApiController]
    [Route("WorkExecution/ProductionLog/[action]")]
    [Authorize]  // ← ADD
    public class ProductionLogController : ControllerBase
    {
        private readonly IProductionLogService _logService;

        public ProductionLogController(IProductionLogService logService)
        {
            _logService = logService;
        }

        // GET WorkExecution/ProductionLog/GetAll
        [HttpGet]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Finance,Auditor")]
        public async Task<IActionResult> GetAll()
        {
            var result = await _logService.GetAllAsync();
            return Ok(result);
        }

        // GET WorkExecution/ProductionLog/GetByWorkOrder/{woid}
        [HttpGet("{woid}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetByWorkOrder(Guid woid)
        {
            var result = await _logService.GetByWorkOrderAsync(woid);
            return Ok(result);
        }

        // GET WorkExecution/ProductionLog/GetByOperation/{woid}
        [HttpGet("{opId}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetByOperation(Guid opId)
        {
            var result = await _logService.GetByOperationAsync(opId);
            return Ok(result);
        }

        
        // POST WorkExecution/ProductionLog/Create
        [HttpPost]
        [Authorize(Roles = "Admin,Supervisor,Operator")]  // ← ADD
        public async Task<IActionResult> Create([FromBody] ProductionLogRequestDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _logService.CreateAsync(dto);
            return Ok(result);
        }
    }
}