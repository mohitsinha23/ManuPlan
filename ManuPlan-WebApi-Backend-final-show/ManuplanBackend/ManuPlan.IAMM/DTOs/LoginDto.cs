using System.ComponentModel.DataAnnotations;

namespace ManuPlan.IAM.DTOs
{
    public class LoginDto
    {
        [Required(ErrorMessage = "Email is required!")]
        [EmailAddress(ErrorMessage = "Invalid email formate!")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required!")]
        public string Password { get; set; }
    }
}
