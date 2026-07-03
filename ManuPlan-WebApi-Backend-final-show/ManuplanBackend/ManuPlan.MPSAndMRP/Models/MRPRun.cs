using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Models
{
    public class MRPRun
    {
        [Key]
        public Guid RunID { get; set; } = Guid.NewGuid();

        [Required]
        public DateTime RunDate { get; set; } = DateTime.UtcNow;

        public string ParametersJSON { get; set; }

        public string ResultsSummaryJSON { get; set; } = "Pending...";

        [Required]
        public Guid GeneratedBy { get; set; }

        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

        [Required]
        public MRPRunStatus Status { get; set; } = MRPRunStatus.Pending;

        public ICollection<PlannedOrder> PlannedOrders { get; set; }
    }
}
