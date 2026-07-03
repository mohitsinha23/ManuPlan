using System.Security.Claims;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.WorkExecution.Controllers
{
    [ApiController]
    [Route("WorkExecution/WorkOperation/[action]")]
    [Authorize]  // ← ADD
    public class WorkOperationController : ControllerBase
    {
        private readonly IWorkOperationService _operationService;
        private readonly IHttpClientFactory    _httpFactory;
        private readonly IConfiguration        _config;
        private readonly ILogger<WorkOperationController> _logger;

        public WorkOperationController(
            IWorkOperationService             operationService,
            IHttpClientFactory                httpFactory,
            IConfiguration                    config,
            ILogger<WorkOperationController>  logger)
        {
            _operationService = operationService;
            _httpFactory      = httpFactory;
            _config           = config;
            _logger           = logger;
        }

        // GET WorkExecution/WorkOperation/GetByWorkOrder/{woid}
        [HttpGet("GetByWorkOrder/{woid}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetByWorkOrder(Guid woid)
        {
            var result = await _operationService.GetByWorkOrderAsync(woid);
            return Ok(result);
        }

        // GET WorkExecution/WorkOperation/GetByAssignedOperator/{operatorId}
        [HttpGet("GetByAssignedOperator/{operatorId}")]
        [Authorize(Roles = "Admin,Supervisor,Operator")]
        public async Task<IActionResult> GetByAssignedOperator(Guid operatorId)
        {
            var result = await _operationService.GetByAssignedOperatorAsync(operatorId);
            return Ok(result);
        }

        // GET WorkExecution/WorkOperation/GetById/{id}
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin,Planner,Supervisor,Operator,Finance,Auditor")]  // ← ADD
        public async Task<IActionResult> GetById(Guid id)
        {
            var result = await _operationService
                .GetByIdAsync(id);

            if (result == null)
                return NotFound(
                    "The requested work operation was not found.");

            return Ok(result);
        }

        // POST WorkExecution/WorkOperation/Create
        [HttpPost]
        [Authorize(Roles = "Admin,Planner,Supervisor")]  // ← ADD
        public async Task<IActionResult> Create([FromBody] WorkOperationRequestDTO dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _operationService.CreateAsync(dto);

            // If operation is assigned to a specific operator → create a task for them.
            // The supervisor/admin who created it = assignedBy (from JWT).
            if (dto.AssignedToFK.HasValue && dto.AssignedToFK.Value != Guid.Empty)
            {
                var assignedBy = GetUserId();
                _ = SendOperatorTaskAsync(dto, assignedBy);
            }

            return Ok(result);
        }

        private Guid GetUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
        }

        // Short WO label for display — LAST 6 chars of the GUID (uppercase),
        // matching the frontend convention (slice(-6)) so task/notification
        // titles read the same as the Work Orders / Operations tables.
        private static string ShortWo(Guid woid)
        {
            var clean = woid.ToString().Replace("-", "").ToUpper();
            return clean.Substring(clean.Length - 6);
        }

        // PATCH WorkExecution/WorkOperation/UpdateStatus/{id}
        [HttpPatch("{id}")]
        [Authorize(Roles = "Admin,Supervisor,Operator")]  // ← ADD
        public async Task<IActionResult> UpdateStatus(
            Guid id,
            [FromBody] UpdateWorkOperationStatusDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _operationService
                .UpdateStatusAsync(id, dto);

            if (result == null)
                return NotFound(
                    "The work operation could not be found for the given ID.");

            // When an operator completes an operation → notify the Supervisor.
            if (string.Equals(result.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                _ = SendOperationCompletedNotificationAsync(result);

            return Ok(result);
        }

        // ─── Private: notify Supervisor when an operation is completed ────────
        private Task SendOperationCompletedNotificationAsync(WorkOperationResponseDTO op)
        {
            // Capture token NOW (on the request thread) — HttpContext.Request is
            // disposed once the controller returns, so reading it inside Task.Run
            // would throw ObjectDisposedException and silently drop the notification.
            var token    = Request.Headers["Authorization"]
                           .ToString().Replace("Bearer ", "");
            var notifUrl = _config["NotificationService:GatewayRoleUrl"]
                           ?? "http://localhost:5000/manuplan/notifications/role";

            return Task.Run(async () =>
            {
                try
                {
                    var shortWoid = ShortWo(op.WOID);

                    var payload = new
                    {
                        targetRole = "Supervisor",
                        entityID   = op.WOID.ToString(),
                        message    = $"Operation #{op.OpSeq} for WO-{shortWoid} has been " +
                                     $"COMPLETED by the operator.",
                        category   = "WorkOrder",
                        severity   = "Info"
                    };

                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(
                        json, System.Text.Encoding.UTF8, "application/json");

                    var client = _httpFactory.CreateClient();
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                    await client.PostAsync(notifUrl, content);

                    _logger.LogInformation(
                        "Operation-complete notification sent to Supervisor for Op #{Seq} on WO {WOID}",
                        op.OpSeq, op.WOID);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Operation-complete notification failed for WO {WOID}. Main flow unaffected.",
                        op.WOID);
                }
            });
        }

        [HttpPatch("{workCenterId}")]
        [Authorize(Roles = "Admin,Supervisor,Planner")]
        public async Task<IActionResult> HoldByWorkCenter(Guid workCenterId)
        {
            await _operationService
                .HoldByWorkCenterAsync(workCenterId);

            return Ok(new
            {
                message = "All InProgress operations for the " +
                          "specified work center have been placed OnHold."
            });
        }

        // ─── Private: Task for specific assigned Operator ─────────────────────
        private Task SendOperatorTaskAsync(
            WorkOperationRequestDTO      dto,
            Guid                         assignedBy)
        {
            // ─── Capture request-scoped values NOW (on the request thread) ───
            // Once the controller returns, HttpContext.Request is disposed.
            // Reading Request.Headers inside Task.Run caused an intermittent
            // ObjectDisposedException — so only the fastest of several rapid
            // operation-creates managed to send its task before disposal.
            // Capturing here (synchronously) makes every task reliable.
            var token      = Request.Headers["Authorization"]
                             .ToString().Replace("Bearer ", "");
            var notifUrl   = _config["NotificationService:Url"]
                             ?? "http://localhost:5011";

            return Task.Run(async () =>
            {
                try
                {
                    var shortWoid  = ShortWo(dto.WOID!.Value);

                    // Create task for specific operator (not role-based)
                    var payload = new
                    {
                        assignedToID = dto.AssignedToFK!.Value,
                        assignedByID = assignedBy,   // Supervisor/Admin who created the operation
                        title        = $"Complete Operation #{dto.OpSeq} for WO-{shortWoid}",
                        description  = $"You have been assigned to Operation " +
                                       $"#{dto.OpSeq} for Work Order {dto.WOID}. " +
                                       $"Planned: {dto.PlannedStartAt:dd MMM} — " +
                                       $"{dto.PlannedEndAt:dd MMM}.",
                        entityID     = dto.WOID.ToString(),
                        entityType   = "WorkOrder",
                        priority     = "High",
                        category     = "Production",
                        dueDate      = dto.PlannedEndAt
                    };

                    var json    = System.Text.Json.JsonSerializer.Serialize(payload);
                    var content = new StringContent(
                        json, System.Text.Encoding.UTF8, "application/json");

                    var client = _httpFactory.CreateClient();
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                    await client.PostAsync($"{notifUrl}/api/tasks", content);

                    _logger.LogInformation(
                        "Task sent to Operator {OperatorID} for Operation #{Seq} on WO {WOID}",
                        dto.AssignedToFK.Value, dto.OpSeq, dto.WOID);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Operator task notification failed for WO {WOID}. Main flow unaffected.",
                        dto.WOID);
                }
            });
        }
    }
}