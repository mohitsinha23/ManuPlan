using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Services;
using ManuPlan.IAM.Helpers;
using ManuPlan.IAMM.Helpers;

namespace ManuPlan.IAM.Controllers
{
    [ApiController]
    [Route("IAM/auditlogs")]
    [Authorize(Roles = AuthRoles.Admin+","+AuthRoles.Auditor)]
    public class AuditLogController : ControllerBase
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        

        [HttpGet("all")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var logs = await _auditLogService.GetAllAsync();
            return Ok(ApiResponse<object>.SuccessResponse(logs, ApiMessages.AuditLogFetch));
        }

        [HttpGet("details/{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(Guid id)
        {
            var log = await _auditLogService.GetByIdAsync(id);
            if (log == null)
                return NotFound(ApiResponse<object>.FailResponse(ApiMessages.AuditLogNotFound));
            return Ok(ApiResponse<object>.SuccessResponse(log, ApiMessages.AuditLogFetch));
        }

        [HttpGet("user/{userId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByUserId(Guid userId)
        {
            var logs = await _auditLogService.GetByUserIdAsync(userId);
            return Ok(ApiResponse<object>.SuccessResponse(logs, ApiMessages.AuditLogFetch));
        }

        [HttpPost("post")]
        [Authorize(Roles = AuthRoles.Admin)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Add([FromBody] CreateAuditLogDto dto)
        {
            await _auditLogService.AddAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.AuditLogAddedSuccessfully));
        }
    }
}
