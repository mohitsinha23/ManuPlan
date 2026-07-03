using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ManuPlan.WorkExecution.Enums;

namespace ManuPlan.WorkExecution.Models
{
    public class WorkOperation
    {
        [Key]
        public Guid OpID { get; set; } = Guid.NewGuid();

        [Required]
        public Guid WOID { get; set; }

        [Required]
        public int OpSeq { get; set; }

        [Required]
        public Guid WorkCenterID { get; set; }

        public Guid? AssignedToFK { get; set; }

        public DateTime? StartAt { get; set; }
        public DateTime? EndAt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ActualTime { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal OutputQty { get; set; } = 0;

        [Column(TypeName = "decimal(18,2)")]
        public decimal ScrapQty { get; set; } = 0;

        [Required]
        public OperationStatus Status { get; set; } = OperationStatus.Pending;

        [ForeignKey("WOID")]
        public WorkOrder WorkOrder { get; set; }

        public ICollection<ProductionLog> ProductionLogs { get; set; }
    }
}
