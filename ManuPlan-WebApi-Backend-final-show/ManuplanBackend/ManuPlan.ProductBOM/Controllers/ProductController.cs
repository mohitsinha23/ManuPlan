using Microsoft.AspNetCore.Mvc;
using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Services.Interfaces;
using ManuPlan.ProductBOM.Helpers;
using Microsoft.AspNetCore.Authorization;

namespace ManuPlan.ProductBOM.Controllers
{
    [ApiController]
    [Route("api/products")]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductController(IProductService productService)
        {
            _productService = productService;
        }

       

        [HttpGet("all")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetAll()
        {
            var products = await _productService.GetAllProductsAsync();
            return Ok(ApiResponse<object>.SuccessResponse(products, ApiMessage.ProductFetchedSuccessfully));
        }

        [HttpGet("raw-materials")]
        [Authorize(Roles = "Admin,Planner,Material")]
        public async Task<IActionResult> GetRawMaterials()
        {
            var products = await _productService.GetRawMaterialsAsync();
            return Ok(ApiResponse<object>.SuccessResponse(products, ApiMessage.RawMaterialsFetchedSuccessfully));
        }

        [HttpGet("details/{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Quality,Material,Finance,Auditor")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
                return NotFound(ApiResponse<object>.FailResponse(ErrorMessages.ProductNotFound));
            return Ok(ApiResponse<object>.SuccessResponse(product, ApiMessage.ProductFetchedSuccessfully));
        }

        [HttpPost("create")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> Add([FromBody] CreateProductDto dto)
        {
            await _productService.AddProductAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.ProductAddedSuccessfully));
        }

        [HttpPut("update/{id}")]
        [Authorize(Roles = "Admin,Planner")]
        public async Task<IActionResult> Update(Guid id, [FromBody] CreateProductDto dto)
        {
            await _productService.UpdateProductAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.ProductUpdatedSuccessfully));
        }

        [HttpPatch("status/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateProductStatusDto dto)
        {
            await _productService.UpdateProductStatusAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.ProductStatusUpdatedSuccessfully));
        }

        [HttpDelete("delete/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _productService.DeleteProductAsync(id);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessage.ProductDeletedSuccessfully));
        }
    }
}
