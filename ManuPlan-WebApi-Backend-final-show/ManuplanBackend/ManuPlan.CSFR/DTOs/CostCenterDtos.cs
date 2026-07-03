using System.ComponentModel.DataAnnotations;
using ManuPlan.CSFR.Enums;

namespace ManuPlan.CSFR.DTOs
{
    public class CostCenterCreateDto
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public CostCenterType Type { get; set; }

        [Required, MaxLength(50)]
        public string GLAccount { get; set; } = string.Empty;

        public EntityStatus Status { get; set; } = EntityStatus.Active;
    }

    public class CostCenterUpdateDto
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public CostCenterType Type { get; set; }

        [Required, MaxLength(50)]
        public string GLAccount { get; set; } = string.Empty;

        [Required]
        public EntityStatus Status { get; set; }
    }
}
