using System.ComponentModel.DataAnnotations;

namespace ManuPlan.CapacityPlanning.DTOs
{
    public class UpdateWorkCenterDTO
    {
        [Required(ErrorMessage =
            "Work center name is required.")]
        [MaxLength(100, ErrorMessage =
            "Work center name must not " +
            "exceed 100 characters.")]
        public string Name { get; set; }

        [Required(ErrorMessage =
            "Capacity units is required.")]
        [Range(0.01, double.MaxValue,
            ErrorMessage =
            "Capacity units must be " +
            "greater than zero.")]
        public decimal? CapacityUnits { get; set; }

        [Required(ErrorMessage =
            "Shift pattern is required.")]
        public string ShiftPatternJSON { get; set; }

        [Required(ErrorMessage =
            "Location is required.")]
        [MaxLength(200, ErrorMessage =
            "Location must not exceed " +
            "200 characters.")]
        public string Location { get; set; }
    }
}
