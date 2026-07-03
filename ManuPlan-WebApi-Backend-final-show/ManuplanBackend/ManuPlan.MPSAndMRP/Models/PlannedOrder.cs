using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Models
{
    public class PlannedOrder
    {
        [Key]
        public Guid PlanID { get; set; } = Guid.NewGuid();

        [Required]
        public Guid ProductID { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Qty { get; set; }

        [Required]
        public DateTime RequiredDate { get; set; }

        [Required]
        public SuggestedOrderType SuggestedType { get; set; }

        public int Priority { get; set; } = 1;

        [Required]
        public PlannedOrderStatus Status { get; set; } = PlannedOrderStatus.Open;

        public Guid? RunID { get; set; }

        [ForeignKey("RunID")]
        public MRPRun MRPRun { get; set; }
    }
}
