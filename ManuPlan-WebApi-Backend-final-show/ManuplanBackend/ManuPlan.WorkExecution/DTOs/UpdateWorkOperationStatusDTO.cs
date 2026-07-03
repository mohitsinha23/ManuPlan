using System.ComponentModel.DataAnnotations;
using ManuPlan.WorkExecution.Enums;

namespace ManuPlan.WorkExecution.DTOs
{
    public class UpdateWorkOperationStatusDTO
    {
        [Required]
        public OperationStatus? Status { get; set; }

        public decimal OutputQty { get; set; } = 0;
        public decimal ScrapQty { get; set; } = 0;
        public decimal ActualTime { get; set; } = 0;
    }
}
