using System.ComponentModel.DataAnnotations;

namespace ManuPlan.IAM.DTOs
{
    public class ChangePasswordDto
    {
        [Required(ErrorMessage = "New password is required!")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters!")]
        [RegularExpression(
            @"^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
            ErrorMessage = "Password must have uppercase, lowercase, number and special character!"
        )]
        public string NewPassword { get; set; }
    }
}