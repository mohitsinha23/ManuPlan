using System.ComponentModel.DataAnnotations;
using ManuPlan.CapacityPlanning.Enums;

namespace ManuPlan.CapacityPlanning.DTOs
{
    public class UpdateWorkCenterStatusDTO
    {
        [Required(ErrorMessage =
            "Status is required.")]
        public WorkCenterStatus? Status { get; set; }
    }
}
