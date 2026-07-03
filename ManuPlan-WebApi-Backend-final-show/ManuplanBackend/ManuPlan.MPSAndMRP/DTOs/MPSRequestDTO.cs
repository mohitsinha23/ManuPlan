using System.ComponentModel.DataAnnotations;

namespace ManuPlan.MPSAndMRP.DTOs
{
    public class MPSRequestDTO
    {
        [Required(ErrorMessage = "Product Id is Required.")]
        public Guid? ProductID { get; set; }

        [Required(ErrorMessage = "Start Date/Time is Required.")]
        public DateTime? PeriodStart { get; set; }

        [Required(ErrorMessage = "End Date/Time is Required.")]
        public DateTime? PeriodEnd { get; set; }

        [Required(ErrorMessage = "Demand Plan is Required.")]
        public string DemandPlanJSON { get; set; }

    }
}
