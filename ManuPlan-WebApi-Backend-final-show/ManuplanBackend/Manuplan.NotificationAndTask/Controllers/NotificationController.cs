using System.Security.Claims;
using Manuplan.NotificationAndTask.DTOs;
using Manuplan.NotificationAndTask.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Manuplan.NotificationAndTask.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService             _service;
        private readonly ILogger<NotificationController>  _logger;

        public NotificationController(
            INotificationService            service,
            ILogger<NotificationController> logger)
        {
            _service = service;
            _logger  = logger;
        }

        // GET /api/notifications/my
        [HttpGet("my")]
        public async Task<IActionResult> GetMy()
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            var list = await _service.GetMyNotificationsAsync(userId);
            return Ok(new { success = true, data = list });
        }

        [HttpGet("my/unread-count")]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            var count = await _service.GetUnreadCountAsync(userId);
            return Ok(new { success = true, data = new { count } });
        }

        [HttpPatch("{id:guid}/read")]
        public async Task<IActionResult> MarkRead(Guid id)
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            await _service.MarkReadAsync(id, userId);
            return Ok(new { success = true, message = "Notification marked as read." });
        }

        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllRead()
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            await _service.MarkAllReadAsync(userId);
            return Ok(new { success = true, message = "All notifications marked as read." });
        }

        [HttpPost("role")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Material,Quality,Finance,Maintenance,Auditor")]
        public IActionResult CreateForRole([FromBody] CreateRoleNotificationDto dto)
        {
            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            _ = _service.CreateForRoleAsync(dto, token);
            return Ok(new { success = true, message = "Notification queued." });
        }

        private Guid GetUserId()
        {
            var claim = User.FindFirstValue(
                "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");
            return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }
    }
}
