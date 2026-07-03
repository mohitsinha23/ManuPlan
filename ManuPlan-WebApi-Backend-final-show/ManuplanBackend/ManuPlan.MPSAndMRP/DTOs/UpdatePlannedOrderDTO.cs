using System.ComponentModel.DataAnnotations;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.DTOs
{
    public class UpdatePlannedOrderDTO
    {
        [Required(ErrorMessage = "The Status field is Required.")]
        public PlannedOrderStatus? Status { get; set; }

        public int Priority { get; set; } = 1;

    }
}