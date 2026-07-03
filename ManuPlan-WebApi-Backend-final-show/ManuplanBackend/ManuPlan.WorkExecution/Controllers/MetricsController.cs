using ManuPlan.WorkExecution.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.WorkExecution.Controllers
{
    // Read-only metric endpoints consumed by ReportAndKPI's aggregation service.
    [ApiController]
    [Route("WorkExecution/Metrics")]
    [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor,Quality")]
    public class MetricsController : ControllerBase
    {
        private readonly IWorkOrderRepository _workOrders;
        private readonly IWorkOperationRepository _operations;
        private readonly IProductionLogRepository _logs;
        private readonly ILogger<MetricsController> _logger;

        public MetricsController(
            IWorkOrderRepository workOrders,
            IWorkOperationRepository operations,
            IProductionLogRepository logs,
            ILogger<MetricsController> logger)
        {
            _workOrders = workOrders;
            _operations = operations;
            _logs = logs;
            _logger = logger;
        }

        [HttpGet("workorders")]
        public async Task<IActionResult> GetWorkOrders(
            [FromQuery] DateTime from,
            [FromQuery] DateTime to,
            [FromQuery] Guid? productId)
        {
            try
            {
                var workOrders = await _workOrders.GetByDateRangeAsync(productId, from, to);
                var data = workOrders.Select(w => new
                {
                    WorkOrderId = w.WOID,
                    w.ProductID,
                    w.QtyPlanned,
                    w.QtyCompleted,
                    w.DueDate,
                    w.ClosedAt,
                    IsOnTime = w.ClosedAt.HasValue && w.ClosedAt.Value.Date <= w.DueDate.Date
                }).ToList();

                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Metrics.GetWorkOrders failed");
                return StatusCode(500, new { success = false, message = "Failed to fetch work order metrics." });
            }
        }

        [HttpGet("operations")]
        public async Task<IActionResult> GetOperations(
            [FromQuery] DateTime from,
            [FromQuery] DateTime to,
            [FromQuery] Guid? productId)
        {
            try
            {
                var ops = await _operations.GetByDateRangeAsync(productId, from, to);
                var data = ops.Select(o => new
                {
                    OperationId = o.OpID,
                    WorkOrderId = o.WOID,
                    Sequence = o.OpSeq,
                    o.ActualTime,
                    o.OutputQty,
                    o.ScrapQty,
                    o.StartAt,
                    o.EndAt
                }).ToList();

                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Metrics.GetOperations failed");
                return StatusCode(500, new { success = false, message = "Failed to fetch operation metrics." });
            }
        }

        [HttpGet("production-logs")]
        public async Task<IActionResult> GetProductionLogs(
            [FromQuery] DateTime from,
            [FromQuery] DateTime to,
            [FromQuery] Guid? productId)
        {
            try
            {
                var logs = await _logs.GetByDateRangeAsync(productId, from, to);
                var data = logs.Select(l => new
                {
                    LogId = l.LogID,
                    WorkOrderId = l.WOID,
                    OperationId = l.OpID,
                    EventType = l.EventType.ToString(),
                    l.Timestamp,
                    Details = l.DetailsJSON
                }).ToList();

                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Metrics.GetProductionLogs failed");
                return StatusCode(500, new { success = false, message = "Failed to fetch production log metrics." });
            }
        }
    }
}
