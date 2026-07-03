using System.ComponentModel.DataAnnotations;

namespace ManuPlan.ReportAndKPI.DTOs
{
    public class OeeRequestDto
    {
        [Range(0.0001, double.MaxValue)]
        public decimal PlannedProductionMinutes { get; set; }

        [Range(0, double.MaxValue)]
        public decimal OperatingMinutes { get; set; }

        [Range(0.0001, double.MaxValue)]
        public decimal IdealCycleMinutesPerUnit { get; set; }

        [Range(0, double.MaxValue)]
        public decimal TotalCount { get; set; }

        [Range(0, double.MaxValue)]
        public decimal GoodCount { get; set; }
    }

    public class OeeResponseDto
    {
        public decimal Availability { get; set; }
        public decimal Performance { get; set; }
        public decimal Quality { get; set; }
        public decimal OEE { get; set; }
        public decimal AvailabilityPercent { get; set; }
        public decimal PerformancePercent { get; set; }
        public decimal QualityPercent { get; set; }
        public decimal OEEPercent { get; set; }
    }

    public class YieldRequestDto
    {
        [Range(0, double.MaxValue)]
        public decimal GoodUnits { get; set; }

        [Range(0.0001, double.MaxValue)]
        public decimal TotalUnitsProduced { get; set; }
    }

    public class YieldResponseDto
    {
        public decimal GoodUnits { get; set; }
        public decimal TotalUnitsProduced { get; set; }
        public decimal YieldPercent { get; set; }
    }

    public class ScrapRateRequestDto
    {
        [Range(0, double.MaxValue)]
        public decimal ScrapQty { get; set; }

        [Range(0.0001, double.MaxValue)]
        public decimal TotalProducedQty { get; set; }
    }

    public class ScrapRateResponseDto
    {
        public decimal ScrapQty { get; set; }
        public decimal TotalProducedQty { get; set; }
        public decimal ScrapRatePercent { get; set; }
    }

    public class OnTimeDeliveryRequestDto
    {
        [Range(0, int.MaxValue)]
        public int OrdersOnTime { get; set; }

        [Range(1, int.MaxValue)]
        public int TotalOrders { get; set; }
    }

    public class OnTimeDeliveryResponseDto
    {
        public int OrdersOnTime { get; set; }
        public int TotalOrders { get; set; }
        public decimal OnTimeDeliveryPercent { get; set; }
    }

    public class CapacityUtilizationRequestDto
    {
        [Range(0, double.MaxValue)]
        public decimal ActualHours { get; set; }

        [Range(0.0001, double.MaxValue)]
        public decimal AvailableHours { get; set; }
    }

    public class CapacityUtilizationResponseDto
    {
        public decimal ActualHours { get; set; }
        public decimal AvailableHours { get; set; }
        public decimal UtilizationPercent { get; set; }
    }
}
