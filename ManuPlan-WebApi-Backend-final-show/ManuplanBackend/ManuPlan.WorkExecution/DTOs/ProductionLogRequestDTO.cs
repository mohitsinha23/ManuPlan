using System.ComponentModel.DataAnnotations;
using ManuPlan.WorkExecution.Enums;

namespace ManuPlan.WorkExecution.DTOs
{
    public class ProductionLogRequestDTO
    {
        [Required]
        public Guid? WOID { get; set; }

        [Required]
        public Guid? OpID { get; set; }

        [Required(ErrorMessage = "The Event Type is Required.")]
        public EventType? EventType { get; set; }

        public string DetailsJSON { get; set; }

        [Required]
        public Guid? PerformedByFK { get; set; }
    }
}
