using ManuPlan.IAM.Enums;

namespace ManuPlan.IAM.DTOs
{
    public class UserResponseDto
    {
        public Guid UserId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public UserRoles Role { get; set; }
        public UserStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
