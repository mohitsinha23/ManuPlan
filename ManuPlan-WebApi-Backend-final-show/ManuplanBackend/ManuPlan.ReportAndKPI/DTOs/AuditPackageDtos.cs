using System.ComponentModel.DataAnnotations;

namespace ManuPlan.ReportAndKPI.DTOs
{
    public class AuditPackageCreateDto
    {
        [Required]
        public DateTime PeriodStart { get; set; }

        [Required]
        public DateTime PeriodEnd { get; set; }

        [Required]
        public string ContentsJSON { get; set; } = "{}";

        [MaxLength(500)]
        public string PackageURI { get; set; } = string.Empty;
    }

    public class AuditPackageUpdateDto
    {
        [Required]
        public DateTime PeriodStart { get; set; }

        [Required]
        public DateTime PeriodEnd { get; set; }

        [Required]
        public string ContentsJSON { get; set; } = "{}";

        [MaxLength(500)]
        public string PackageURI { get; set; } = string.Empty;
    }
}
