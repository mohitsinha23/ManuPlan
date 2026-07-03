using System.ComponentModel.DataAnnotations;

namespace ManuPlan.ReportAndKPI.DTOs
{
    public class KPICreateDto
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(1000)]
        public string Definition { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "999999999")]
        public decimal TargetValue { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal CurrentValue { get; set; }

        [Required, MaxLength(50)]
        public string ReportingPeriod { get; set; } = string.Empty;
    }

    public class KPIUpdateDto
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(1000)]
        public string Definition { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "999999999")]
        public decimal TargetValue { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal CurrentValue { get; set; }

        [Required, MaxLength(50)]
        public string ReportingPeriod { get; set; } = string.Empty;
    }

    public class KPISnapshotDto
    {
        [Range(typeof(decimal), "0", "999999999")]
        public decimal CurrentValue { get; set; }
    }
}
