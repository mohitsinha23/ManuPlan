using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ManuPlan.WorkExecution.Enums;


namespace ManuPlan.WorkExecution.Models
{
    public class WorkOrder
    {
        [Key]
        public Guid WOID { get; set; } = Guid.NewGuid();

        [Required]
        public Guid ProductID { get; set; }

        [Required]
        [MaxLength(20)]
        public string BOMVersion { get; set; }

        [Required]
        [MaxLength(20)]
        public string RoutingVersion { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal QtyPlanned { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal QtyCompleted { get; set; } = 0;

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime DueDate { get; set; }

        public DateTime? ReleasedAt { get; set; }
        public DateTime? InProgressAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? ClosedAt { get; set; }

        [Required]
        public Guid CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Draft;

        public ICollection<WorkOperation> Operations { get; set; }
        public ICollection<ProductionLog> ProductionLogs { get; set; }
    }
}
