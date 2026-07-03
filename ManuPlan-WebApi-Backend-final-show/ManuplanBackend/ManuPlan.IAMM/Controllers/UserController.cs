using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Helpers;
using ManuPlan.IAM.Services.Interface;
using ManuPlan.IAMM.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.IAM.Controllers
{
    [ApiController]
    [Route("IAM/users")]
    [Authorize]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

      
        [HttpGet("all")]
        [Authorize(Roles = AuthRoles.Admin+"," + AuthRoles.Auditor+"," + AuthRoles.Supervisor)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(ApiResponse<object>.SuccessResponse(users, ApiMessages.UsersRetrievedSuccessfully));
        }

    
        [HttpGet("directory")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDirectory()
        {
            var users = await _userService.GetAllUsersAsync();
            var directory = users.Select(u => new { userId = u.UserId, role = u.Role });
            return Ok(ApiResponse<object>.SuccessResponse(directory, ApiMessages.UserDirectoryRetrievedSuccessfully));
        }

        [HttpGet("details/{id}")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(Guid id)
        {
            var user = await _userService.GetUserByIdAsync(id);
            return Ok(ApiResponse<object>.SuccessResponse(user, ApiMessages.UserRetrievedSuccessfully));
        }

        [HttpPost("post")]
        [Authorize(Roles = AuthRoles.Admin)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Add([FromBody] CreateUserDto dto)
        {
            await _userService.AddUserAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.UserAddedSuccessfully));
        }

        [HttpPut("update/{id}")]
        [Authorize(Roles = AuthRoles.Admin)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserDto dto)
        {
            await _userService.UpdateUserAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.UserUpdatedSuccessfully));
        }

        [HttpDelete("delete/{id}")]
        [Authorize(Roles = AuthRoles.Admin)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _userService.DeleteUserAsync(id);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.UserDeletedSuccessfully));
        }

        [HttpPatch("status/{id}")]
        [Authorize(Roles = AuthRoles.Admin)]
        public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] UpdateUserStatusDto dto)
        {
            await _userService.ChangeUserStatusAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.UserStatusUpdatedSuccessfully));
        }

        [HttpPatch("role/{id}")]
        [Authorize(Roles = AuthRoles.Admin)]
        public async Task<IActionResult> ChangeRole(Guid id, [FromBody] UpdateUserRoleDto dto)
        {
            await _userService.ChangeUserRoleAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.UserRoleUpdatedSuccessfully));
        }

        [HttpPatch("admin-reset-password/{id}")]
        [Authorize(Roles = AuthRoles.Admin)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AdminResetPassword(Guid id, [FromBody] ChangePasswordDto dto)
        {
            await _userService.ChangePasswordAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.PasswordResetSuccessfully));
        }

        [HttpPatch("password/{id}")]
        [Authorize] 
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ChangePassword(Guid id, [FromBody] ChangePasswordDto dto)
        {
            
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)
                || !Guid.TryParse(userIdClaim, out var jwtUserId)
                || jwtUserId != id)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    ApiResponse<object>.FailResponse(ApiMessages.CanOnlyChangeOwnPassword));
            }

            await _userService.ChangePasswordAsync(id, dto);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.PasswordChangedSuccessfully));
        }
    }
}
