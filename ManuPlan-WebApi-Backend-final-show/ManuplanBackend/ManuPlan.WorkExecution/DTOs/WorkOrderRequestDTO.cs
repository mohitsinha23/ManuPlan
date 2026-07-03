using System.ComponentModel.DataAnnotations;

namespace ManuPlan.WorkExecution.DTOs
{
    public class WorkOrderRequestDTO
    {
        [Required]
        public Guid? ProductID { get; set; }

        [Required]
        [MaxLength(20)]
        public string BOMVersion { get; set; }

        [Required]
        [MaxLength(20)]
        public string RoutingVersion { get; set; }

        [Required]
        public decimal? QtyPlanned { get; set; }

        [Required]
        public DateTime? StartDate { get; set; }

        [Required]
        public DateTime? DueDate { get; set; }
    }
}
