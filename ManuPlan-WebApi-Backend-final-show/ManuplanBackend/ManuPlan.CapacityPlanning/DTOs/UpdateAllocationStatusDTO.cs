using System.ComponentModel.DataAnnotations;
using ManuPlan.CapacityPlanning.Enums;

namespace ManuPlan.CapacityPlanning.DTOs
{
    public class UpdateAllocationStatusDTO
    {
        [Required(ErrorMessage =
            "Status is required.")]
        public AllocationStatus? Status { get; set; }
    }
}
