using System.ComponentModel.DataAnnotations;
using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.DTOs
{
    public class UpdateUserRoleDto
    {
        [Required(ErrorMessage = "Role is required!")]
        public UserRoles Role { get; set; }
    }
}