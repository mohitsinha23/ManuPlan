using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ManuPlan.CapacityPlanning.Enums;

namespace ManuPlan.CapacityPlanning.Models
{
    public class WorkCenter
    {
        [Key]
        public Guid WorkCenterID { get; set; }
            = Guid.NewGuid();

        [Required]
        [MaxLength(100)]
        public string Name { get; set; }

        [Required]
        public WorkCenterType Type { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal CapacityUnits { get; set; }

        [Required]
        public string ShiftPatternJSON { get; set; }

        [Required]
        [MaxLength(200)]
        public string Location { get; set; }

        [Required]
        public WorkCenterStatus Status { get; set; }
            = WorkCenterStatus.Active;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public ICollection<ResourceAllocation> ResourceAllocations { get; set; }
    }
}
