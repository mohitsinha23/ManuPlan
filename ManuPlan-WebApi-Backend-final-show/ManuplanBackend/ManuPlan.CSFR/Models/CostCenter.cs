using System.ComponentModel.DataAnnotations;
using ManuPlan.CSFR.Enums;

namespace ManuPlan.CSFR.Models
{
    public class CostCenter
    {
        [Key]
        public Guid CostCenterID { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public CostCenterType Type { get; set; }

        [Required]
        [MaxLength(50)]
        public string GLAccount { get; set; } = string.Empty;

        [Required]
        public EntityStatus Status { get; set; } = EntityStatus.Active;
    }
}
