using ManuPlan.ReportAndKPI.DTOs;

namespace ManuPlan.ReportAndKPI.Services
{
    public class DashboardService : IDashboardService
    {
        public OeeResponseDto CalculateOee(OeeRequestDto request)
        {
            var availability = request.PlannedProductionMinutes > 0
                ? request.OperatingMinutes / request.PlannedProductionMinutes
                : 0m;

            var performance = request.OperatingMinutes > 0
                ? (request.IdealCycleMinutesPerUnit * request.TotalCount) / request.OperatingMinutes
                : 0m;

            var quality = request.TotalCount > 0
                ? request.GoodCount / request.TotalCount
                : 0m;

            var oee = availability * performance * quality;

            return new OeeResponseDto
            {
                Availability = Math.Round(availability, 4),
                Performance = Math.Round(performance, 4),
                Quality = Math.Round(quality, 4),
                OEE = Math.Round(oee, 4),
                AvailabilityPercent = Math.Round(availability * 100m, 2),
                PerformancePercent = Math.Round(performance * 100m, 2),
                QualityPercent = Math.Round(quality * 100m, 2),
                OEEPercent = Math.Round(oee * 100m, 2)
            };
        }

        public YieldResponseDto CalculateYield(YieldRequestDto request)
        {
            var yieldPercent = request.TotalUnitsProduced > 0
                ? (request.GoodUnits / request.TotalUnitsProduced) * 100m
                : 0m;

            return new YieldResponseDto
            {
                GoodUnits = request.GoodUnits,
                TotalUnitsProduced = request.TotalUnitsProduced,
                YieldPercent = Math.Round(yieldPercent, 2)
            };
        }

        public ScrapRateResponseDto CalculateScrapRate(ScrapRateRequestDto request)
        {
            var rate = request.TotalProducedQty > 0
                ? (request.ScrapQty / request.TotalProducedQty) * 100m
                : 0m;

            return new ScrapRateResponseDto
            {
                ScrapQty = request.ScrapQty,
                TotalProducedQty = request.TotalProducedQty,
                ScrapRatePercent = Math.Round(rate, 2)
            };
        }

        public OnTimeDeliveryResponseDto CalculateOnTimeDelivery(OnTimeDeliveryRequestDto request)
        {
            var percent = request.TotalOrders > 0
                ? ((decimal)request.OrdersOnTime / request.TotalOrders) * 100m
                : 0m;

            return new OnTimeDeliveryResponseDto
            {
                OrdersOnTime = request.OrdersOnTime,
                TotalOrders = request.TotalOrders,
                OnTimeDeliveryPercent = Math.Round(percent, 2)
            };
        }

        public CapacityUtilizationResponseDto CalculateCapacityUtilization(CapacityUtilizationRequestDto request)
        {
            var percent = request.AvailableHours > 0
                ? (request.ActualHours / request.AvailableHours) * 100m
                : 0m;

            return new CapacityUtilizationResponseDto
            {
                ActualHours = request.ActualHours,
                AvailableHours = request.AvailableHours,
                UtilizationPercent = Math.Round(percent, 2)
            };
        }
    }
}
