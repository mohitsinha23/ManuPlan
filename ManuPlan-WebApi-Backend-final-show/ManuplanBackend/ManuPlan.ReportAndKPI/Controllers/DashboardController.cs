using ManuPlan.ReportAndKPI.DTOs;
using ManuPlan.ReportAndKPI.Services;
using Microsoft.AspNetCore.Authorization;  // ← ADD
using Microsoft.AspNetCore.Mvc;

namespace ManuPlan.ReportAndKPI.Controllers
{
    [ApiController]
    [Route("api/reporting/[controller]")]
    [Authorize(Roles = "Admin,Planner,Supervisor,Finance,Auditor,Quality,Operator,Maintenance")] // ← ADD — sab dashboards dekh sakte
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _service;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(IDashboardService service, ILogger<DashboardController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpPost("oee")]
        public ActionResult<OeeResponseDto> Oee([FromBody] OeeRequestDto request)
        {
            try { return Ok(_service.CalculateOee(request)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating OEE.");
                return StatusCode(500, new { message = "Failed to calculate OEE.", error = ex.Message });
            }
        }

        [HttpPost("yield")]
        public ActionResult<YieldResponseDto> Yield([FromBody] YieldRequestDto request)
        {
            try { return Ok(_service.CalculateYield(request)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating yield.");
                return StatusCode(500, new { message = "Failed to calculate yield.", error = ex.Message });
            }
        }

        [HttpPost("scrap-rate")]
        public ActionResult<ScrapRateResponseDto> ScrapRate([FromBody] ScrapRateRequestDto request)
        {
            try { return Ok(_service.CalculateScrapRate(request)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating scrap rate.");
                return StatusCode(500, new { message = "Failed to calculate scrap rate.", error = ex.Message });
            }
        }

        [HttpPost("on-time-delivery")]
        public ActionResult<OnTimeDeliveryResponseDto> OnTimeDelivery([FromBody] OnTimeDeliveryRequestDto request)
        {
            try { return Ok(_service.CalculateOnTimeDelivery(request)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating on-time delivery.");
                return StatusCode(500, new { message = "Failed to calculate on-time delivery.", error = ex.Message });
            }
        }

        [HttpPost("capacity-utilization")]
        public ActionResult<CapacityUtilizationResponseDto> CapacityUtilization([FromBody] CapacityUtilizationRequestDto request)
        {
            try { return Ok(_service.CalculateCapacityUtilization(request)); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating capacity utilization.");
                return StatusCode(500, new { message = "Failed to calculate capacity utilization.", error = ex.Message });
            }
        }
    }
}