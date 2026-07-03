using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ManuPlan.CapacityPlanning.Enums;

namespace ManuPlan.CapacityPlanning.Models
{
    public class ResourceAllocation
    {
        [Key]
        public Guid AllocID { get; set; }
            = Guid.NewGuid();

        [Required]
        public Guid WorkCenterID { get; set; }

        [Required]
        public Guid WOID { get; set; }

        [Required]
        public Guid OpID { get; set; }

        [Required]
        public DateTime StartAt { get; set; }

        [Required]
        public DateTime EndAt { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal AllocatedHours { get; set; }

        [Required]
        public AllocationStatus Status { get; set; } = AllocationStatus.Planned;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("WorkCenterID")]
        public WorkCenter WorkCenter { get; set; }
    }
}
