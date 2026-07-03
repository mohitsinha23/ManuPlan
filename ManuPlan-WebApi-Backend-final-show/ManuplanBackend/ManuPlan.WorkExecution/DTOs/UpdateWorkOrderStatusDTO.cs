using System.ComponentModel.DataAnnotations;
using ManuPlan.WorkExecution.Enums;

namespace ManuPlan.WorkExecution.DTOs
{
    public class UpdateWorkOrderStatusDTO
    {
        [Required(ErrorMessage = "The Status field is Required.")]
        public WorkOrderStatus? Status { get; set; }
    }
}
