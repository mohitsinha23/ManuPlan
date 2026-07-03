using System.ComponentModel.DataAnnotations;

namespace ManuPlan.WorkExecution.DTOs
{
    public class UpdateWorkOrderDTO
    {
        [Required]
        public decimal? QtyPlanned { get; set; }

        [Required]
        public DateTime? StartDate { get; set; }

        [Required]
        public DateTime? DueDate { get; set; }

        [Required]
        [MaxLength(20)]
        public string BOMVersion { get; set; }

        [Required]
        [MaxLength(20)]
        public string RoutingVersion { get; set; }
    }
}
