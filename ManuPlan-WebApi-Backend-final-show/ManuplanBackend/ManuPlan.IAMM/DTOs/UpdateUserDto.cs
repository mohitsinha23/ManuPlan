using System.ComponentModel.DataAnnotations;
using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.DTOs
{
    public class UpdateUserDto
    {
        [Required(ErrorMessage = "Name is required!")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Email is required!")]
        [EmailAddress(ErrorMessage = "Invalid email format!")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Role is required!")]
        public UserRoles Role { get; set; }
    }
}
