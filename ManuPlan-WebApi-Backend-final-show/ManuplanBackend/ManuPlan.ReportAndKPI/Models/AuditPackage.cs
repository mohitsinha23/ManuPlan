using System.ComponentModel.DataAnnotations;

namespace ManuPlan.ReportAndKPI.Models
{
    public class AuditPackage
    {
        [Key]
        public Guid PackageID { get; set; }

        [Required]
        public DateTime PeriodStart { get; set; }

        [Required]
        public DateTime PeriodEnd { get; set; }

        [Required]
        public string ContentsJSON { get; set; } = "{}";

        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        public string PackageURI { get; set; } = string.Empty;
    }
}
