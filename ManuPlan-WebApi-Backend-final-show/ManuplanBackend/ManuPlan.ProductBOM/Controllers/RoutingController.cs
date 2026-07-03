using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Services.Interfaces;
using ManuPlan.ProductBOM.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.ProductBOM.Controllers
{
    [ApiController]
    [Route("api/routings")]
    [Authorize]
    public class RoutingController : ControllerBase
    {
        private readonly IRoutingService _routingService;

        public RoutingController(IRoutingService routingService)
        {
            _routingService = routingService;
        }


        [HttpGet("all")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetAll()
        {
            var routings = await _routingService.GetAllRoutingsAsync();
            return Ok(ApiResponse<object>.SuccessResponse(routings, ApiMessage.RoutingFetchedSuccessfully));
        }

        [HttpGet("details/{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var routing = await _routingService.GetRoutingByIdAsync(id);
            if (routing == null)
                return NotFound(ApiResponse<object>.FailResponse(ErrorMessages.RoutingNotFound));
            return Ok(ApiResponse<object>.SuccessResponse(routing, ApiMessage.RoutingFetchedSuccessfully));
        }

        [HttpGet("product/{productId}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetByProductId(Guid productId)
        {
            var routings = await _routingService.GetRoutingsByProductIdAsync(productId);
            return Ok(ApiResponse<object>.SuccessResponse(routings, ApiMessage.RoutingFetchedSuccessfully));
        }

        [HttpPost("create")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> Add([FromBody] CreateRoutingDto dto)
        {
            await _routingService.AddRoutingAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.RoutingAddedSuccessfully));
        }

        [HttpPut("update/{id}")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> Update(Guid id, [FromBody] CreateRoutingDto dto)
        {
            await _routingService.UpdateRoutingAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.RoutingUpdatedSuccessfully));
        }

        [HttpPatch("status/{id}")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateRoutingStatusDto dto)
        {
            await _routingService.UpdateRoutingStatusAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.RoutingStatusUpdatedSuccessfully));
        }

        [HttpDelete("delete/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _routingService.DeleteRoutingAsync(id);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.RoutingDeletedSuccessfully));
        }
    }
}
