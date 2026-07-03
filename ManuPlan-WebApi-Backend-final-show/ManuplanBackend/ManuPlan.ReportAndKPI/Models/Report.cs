using System.ComponentModel.DataAnnotations;
using ManuPlan.ReportAndKPI.Enums;

namespace ManuPlan.ReportAndKPI.Models
{
    public class Report
    {
        [Key]
        public Guid ReportID { get; set; }

        [Required]
        public ReportScope Scope { get; set; }

        [Required]
        public string ParametersJSON { get; set; } = "{}";

        [Required]
        public string MetricsJSON { get; set; } = "{}";

        [Required]
        public Guid GeneratedByFK { get; set; }

        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        public string ReportURI { get; set; } = string.Empty;
    }
}
