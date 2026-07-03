using System.ComponentModel.DataAnnotations;
using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.DTOs
{
    public class CreateUserDto
    {
        [Required(ErrorMessage = "Name is Required!")]
        public string Name { get; set; }
        [Required(ErrorMessage = "Email is required!")]
        [EmailAddress(ErrorMessage = "Invalid email format!")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required!")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters!")]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
            ErrorMessage = "Password must have uppercase, lowercase, number and special character!")]
        public string Password { get; set; }

        [Required(ErrorMessage = "Role is required!")]
        public UserRoles Role { get; set; }

    }
}
