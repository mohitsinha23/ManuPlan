using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Services.Interfaces;
using ManuPlan.ProductBOM.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.ProductBOM.Controllers
{
    [ApiController]
    [Route("api/boms")]
    [Authorize]
    public class BOMController : ControllerBase
    {
        private readonly IBOMService _bomService;

        public BOMController(IBOMService bomService)
        {
            _bomService = bomService;
        }

        [HttpGet("all")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetAll()
        {
            var boms = await _bomService.GetAllBOMsAsync();
            return Ok(ApiResponse<object>.SuccessResponse(boms, ApiMessage.fetchedSuccessfully));
        }

        [HttpGet("details/{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var bom = await _bomService.GetBOMByIdAsync(id);
            if (bom == null)
                return NotFound(ApiResponse<object>.FailResponse(ErrorMessages.BomNotFound));
            return Ok(ApiResponse<object>.SuccessResponse(bom, ApiMessage.fetchedSuccessfully));
        }

        [HttpGet("product/{productId}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetByProductId(Guid productId)
        {
            var boms = await _bomService.GetBOMsByProductIdAsync(productId);
            return Ok(ApiResponse<object>.SuccessResponse(boms, ApiMessage.fetchedSuccessfully));
        }


        [HttpPost("create")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> Add([FromBody] CreateBOMDto dto)
        {
            await _bomService.AddBOMAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.addedSuccessfully));
        }

        [HttpPut("update/{id}")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> Update(Guid id, [FromBody] CreateBOMDto dto)
        {
            await _bomService.UpdateBOMAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.updatedSuccessfully));
        }

        [HttpPatch("status/{id}")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateBOMStatusDto dto)
        {
            await _bomService.UpdateBOMStatusAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.statusUpdatedSuccessfully));
        }

        [HttpDelete("delete/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _bomService.DeleteBOMAsync(id);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.deletedSuccessfully));
        }


        [HttpGet("explode/{productId}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Material,Finance,Auditor")]
        public async Task<IActionResult> ExplodeBOM(Guid productId, [FromQuery] decimal qty = 1)
        {
            try
            {
                if (qty <= 0)
                    return BadRequest(ApiResponse<object>.FailResponse(ApiMessage.qualityMustBeGreaterThanZero));

                var result = await _bomService.ExplodeBOMAsync(productId, qty);
                return Ok(ApiResponse<object>.SuccessResponse(result, ApiMessage.BomExplodedSuccessfully));
            }
            catch (Exception ex)
            {
                return BadRequest(ApiResponse<object>.FailResponse(ex.Message));
            }
        }
    }
}
