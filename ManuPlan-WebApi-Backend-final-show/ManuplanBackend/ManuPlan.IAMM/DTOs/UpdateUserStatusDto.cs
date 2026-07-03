using System.ComponentModel.DataAnnotations;
using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.DTOs
{
    public class UpdateUserStatusDto
    {
        [Required(ErrorMessage = "Status is required!")]
        public UserStatus Status { get; set; }
    }
}
