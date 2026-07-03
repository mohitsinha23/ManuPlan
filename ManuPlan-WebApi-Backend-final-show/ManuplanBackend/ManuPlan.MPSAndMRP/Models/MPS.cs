using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Models
{
    public class MPS
    {
        [Key]
        public Guid MPSID { get; set; } = Guid.NewGuid();

        [Required]
        public Guid ProductID { get; set; }

        [Required]
        public DateTime PeriodStart { get; set; }

        [Required]
        public DateTime PeriodEnd { get; set; }

        [Required]
        public string DemandPlanJSON { get; set; }

        [Required]
        public Guid CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public MPSStatus Status { get; set; } = MPSStatus.Draft;
    }
}
