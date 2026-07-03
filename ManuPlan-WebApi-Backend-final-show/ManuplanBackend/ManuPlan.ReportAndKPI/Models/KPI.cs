using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManuPlan.ReportAndKPI.Models
{
    public class KPI
    {
        [Key]
        public Guid KPIID { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(1000)]
        public string Definition { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,4)")]
        public decimal TargetValue { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal CurrentValue { get; set; }

        [Required, MaxLength(50)]
        public string ReportingPeriod { get; set; } = string.Empty;

        public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
