using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services
{
    public interface IDashboardService
    {
        OeeResponseDto CalculateOee(OeeRequestDto request);
        YieldResponseDto CalculateYield(YieldRequestDto request);
        ScrapRateResponseDto CalculateScrapRate(ScrapRateRequestDto request);
        OnTimeDeliveryResponseDto CalculateOnTimeDelivery(OnTimeDeliveryRequestDto request);
        CapacityUtilizationResponseDto CalculateCapacityUtilization(CapacityUtilizationRequestDto request);
    }
}
