using ManuPlan.IAM.DTOs;
using ManuPlan.IAM.Helpers;
using ManuPlan.IAM.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.IAM.Controllers
{
    [ApiController]
    [Route("IAM/auth")]

    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }



        [HttpPost("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var token = await _authService.LoginAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(new { Token = token }, ApiMessages.LoginSuccessful));
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
                return Unauthorized(ApiResponse<object>.FailResponse(ApiMessages.InvalidToken));

            await _authService.LogoutAsync(userId);
            return Ok(ApiResponse<object>.SuccessResponse(null, ApiMessages.SuccessFullyLoggedOut));
        }

        [HttpPost("verify-otp")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpDto dto)
        {
            var token = await _authService.VerifyOtpAsync(dto);
            return Ok(ApiResponse<object>.SuccessResponse(new { Token = token }, ApiMessages.LoginSuccessful));
        }
    }
}
