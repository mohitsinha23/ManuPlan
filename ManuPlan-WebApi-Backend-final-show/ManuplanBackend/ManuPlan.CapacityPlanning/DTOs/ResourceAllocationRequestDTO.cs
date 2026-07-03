using System.ComponentModel.DataAnnotations;

namespace ManuPlan.CapacityPlanning.DTOs
{
    public class ResourceAllocationRequestDTO
    {
        [Required(ErrorMessage =
            "Work center ID is required.")]
        public Guid? WorkCenterID { get; set; }

        [Required(ErrorMessage =
            "Work order ID is required.")]
        public Guid? WOID { get; set; }

        [Required(ErrorMessage =
            "Operation ID is required.")]
        public Guid? OpID { get; set; }

        [Required(ErrorMessage =
            "Start time is required.")]
        public DateTime? StartAt { get; set; }

        [Required(ErrorMessage =
            "End time is required.")]
        public DateTime? EndAt { get; set; }

        [Required(ErrorMessage =
            "Allocated hours is required.")]
        [Range(0.01, double.MaxValue,
            ErrorMessage =
            "Allocated hours must be " +
            "greater than zero.")]
        public decimal? AllocatedHours { get; set; }
    }
}
