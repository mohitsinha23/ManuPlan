using System.ComponentModel.DataAnnotations;
using ManuPlan.ReportAndKPI.Enums;

namespace ManuPlan.ReportAndKPI.DTOs
{
    public class ReportCreateDto
    {
        [Required]
        public ReportScope Scope { get; set; }

        [Required]
        public string ParametersJSON { get; set; } = "{}";

        [Required]
        public string MetricsJSON { get; set; } = "{}";

        [Required]
        public Guid GeneratedByFK { get; set; }

        [MaxLength(500)]
        public string ReportURI { get; set; } = string.Empty;
    }

    public class ReportUpdateDto
    {
        [Required]
        public ReportScope Scope { get; set; }

        [Required]
        public string ParametersJSON { get; set; } = "{}";

        [Required]
        public string MetricsJSON { get; set; } = "{}";

        [MaxLength(500)]
        public string ReportURI { get; set; } = string.Empty;
    }

    public class ReportResponseDto
    {
        public Guid ReportID { get; set; }
        public ReportScope Scope { get; set; }
        public string ParametersJSON { get; set; } = "{}";
        public string MetricsJSON { get; set; } = "{}";
        public Guid GeneratedByFK { get; set; }
        public string GeneratedByName { get; set; } = "Unknown";
        public DateTime GeneratedAt { get; set; }
        public string ReportURI { get; set; } = string.Empty;
    }
}
