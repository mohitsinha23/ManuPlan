using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.WorkExecution.Controllers
{
    [ApiController]
    [Route("WorkExecution/[controller]")]
    [Authorize]  // ← ADD
    public class WorkOrderController : ControllerBase
    {
        private readonly IWorkOrderService _workOrderService;

        public WorkOrderController(IWorkOrderService workOrderService)
        {
            _workOrderService = workOrderService;
        }

        // GET WorkExecution/WorkOrder  OR  GET WorkExecution/WorkOrder/GetAll
        [HttpGet]
        [HttpGet("GetAll")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Finance,Auditor,Quality,Material,Maintenance,Inspector")]
        public async Task<IActionResult> GetAll()
        {
            var result = await _workOrderService.GetAllAsync();
            return Ok(result);
        }

        // GET WorkExecution/WorkOrder/GetByAssignedOperator/{operatorId}
        [HttpGet("GetByAssignedOperator/{operatorId}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator")]
        public async Task<IActionResult> GetByAssignedOperator(Guid operatorId)
        {
            var result = await _workOrderService.GetByAssignedOperatorAsync(operatorId);
            return Ok(result);
        }

        // GET WorkExecution/WorkOrder/{id}  OR  GET WorkExecution/WorkOrder/GetById/{id}
        [HttpGet("{id:guid}")]
        [HttpGet("GetById/{id:guid}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Finance,Auditor,Quality,Material,Maintenance,Inspector")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _workOrderService
                .GetByIdAsync(id);

            if (result == null)
                return NotFound(
                    "The requested work order was not found.");

            return Ok(result);
        }

        // POST WorkExecution/WorkOrder  OR  POST WorkExecution/WorkOrder/Create
        [HttpPost]
        [HttpPost("Create")]
        [Authorize(Roles = "Admin,Planner,Supervisor")]
        public async Task<IActionResult> Create([FromBody] WorkOrderRequestDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _workOrderService.CreateAsync(dto);
            return Ok(result);
        }

        // PUT WorkExecution/WorkOrder/Update/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor")]  // ← ADD
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateWorkOrderDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _workOrderService
                .UpdateAsync(id, dto);

            if (result == null)
                return NotFound(
                    "The work order could not be found for the given ID.");

            return Ok(result);
        }

        // PATCH WorkExecution/WorkOrder/{id}  OR  PATCH WorkExecution/WorkOrder/UpdateStatus/{id}
        [HttpPatch("{id}")]
        [HttpPatch("UpdateStatus/{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator")]
        public async Task<IActionResult> UpdateStatus(
            Guid id,
            [FromBody] UpdateWorkOrderStatusDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _workOrderService
                .UpdateStatusAsync(id, dto);

            if (result == null)
                return NotFound(
                    "The work order could not be found for the given ID.");

            return Ok(result);
        }

        // DELETE WorkExecution/WorkOrder/Delete/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]  // ← ADD
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _workOrderService.DeleteAsync(id);

            if (!result)
                return NotFound(
                    "The work order could not be found or was already deleted.");

            return Ok(
                "The work order was deleted successfully.");
        }
    }
}