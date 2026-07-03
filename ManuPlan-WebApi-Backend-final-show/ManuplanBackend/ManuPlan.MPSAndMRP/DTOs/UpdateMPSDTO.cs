using System.ComponentModel.DataAnnotations;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.DTOs
{
    public class UpdateMPSDTO
    {
        [Required(ErrorMessage = "Start Date/Time is Required")]
        public DateTime? PeriodStart { get; set; }

        [Required(ErrorMessage = "End Date/Time is Required.")]
        public DateTime? PeriodEnd { get; set; }

        [Required(ErrorMessage = "Demand Plan is Required.")]
        public string DemandPlanJSON { get; set; }

        [Required(ErrorMessage = "The Status field is Required.")]
        public MPSStatus? Status { get; set; }
    }
}
