using System.Security.Claims;
using Manuplan.NotificationAndTask.DTOs;
using Manuplan.NotificationAndTask.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Manuplan.NotificationAndTask.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    [Authorize]
    public class TaskController : ControllerBase
    {
        private readonly ITaskService             _service;
        private readonly ILogger<TaskController>  _logger;

        public TaskController(ITaskService service, ILogger<TaskController> logger)
        {
            _service = service;
            _logger  = logger;
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMy()
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            var list = await _service.GetMyTasksAsync(userId);
            return Ok(new { success = true, data = list });
        }

        [HttpGet("my/pending-count")]
        public async Task<IActionResult> GetPendingCount()
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            var count = await _service.GetPendingCountAsync(userId);
            return Ok(new { success = true, data = new { count } });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Planner,Supervisor,Quality,Maintenance")]
        public async Task<IActionResult> Create([FromBody] CreateTaskDto dto)
        {
            await _service.CreateAsync(dto);
            return Ok(new { success = true, message = "Task created." });
        }

        [HttpPost("role")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Material,Quality,Finance,Maintenance,Auditor")]
        public IActionResult CreateForRole([FromBody] CreateRoleTaskDto dto)
        {
            var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
            _ = _service.CreateForRoleAsync(dto, token);
            return Ok(new { success = true, message = "Task queued." });
        }

        [HttpPatch("{id:guid}/start")]
        public async Task<IActionResult> Start(Guid id)
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            await _service.StartAsync(id, userId);
            return Ok(new { success = true, message = "Task started." });
        }

        [HttpPatch("{id:guid}/complete")]
        public async Task<IActionResult> Complete(Guid id, [FromBody] CompleteTaskDto? dto)
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            await _service.CompleteAsync(id, userId, dto?.CompletionNote);
            return Ok(new { success = true, message = "Task completed." });
        }

        [HttpPatch("{id:guid}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var userId = GetUserId();
            if (userId == Guid.Empty) return Unauthorized(new { success = false, message = "Invalid token." });

            await _service.CancelAsync(id, userId);
            return Ok(new { success = true, message = "Task cancelled." });
        }

        private Guid GetUserId()
        {
            var claim = User.FindFirstValue(
                "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier");
            return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }
    }
}
