using System.ComponentModel.DataAnnotations;

namespace ManuPlan.WorkExecution.DTOs
{
    public class WorkOperationRequestDTO
    {
        [Required]
        public Guid? WOID { get; set; }

        [Required]
        public int? OpSeq { get; set; }

        [Required]
        public Guid? WorkCenterID { get; set; }

        public Guid? AssignedToFK { get; set; }

        [Required(ErrorMessage = "Planned start time is required for capacity planning.")]
        public DateTime? PlannedStartAt { get; set; }

        [Required(ErrorMessage = "Planned end time is required for capacity planning.")]
        public DateTime? PlannedEndAt { get; set; }

        [Required(ErrorMessage =
            "Allocated hours is required.")]
        [Range(0.01, double.MaxValue,
            ErrorMessage =
            "Allocated hours must be greater than zero.")]
        public decimal? AllocatedHours { get; set; }
    }
}
