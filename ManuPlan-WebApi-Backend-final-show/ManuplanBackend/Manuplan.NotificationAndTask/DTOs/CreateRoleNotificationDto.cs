using Manuplan.NotificationAndTask.Enums;

namespace Manuplan.NotificationAndTask.DTOs
{
    public class CreateRoleNotificationDto
    {
        public string TargetRole { get; set; } = string.Empty;
        public string EntityID   { get; set; } = string.Empty;
        public string Message    { get; set; } = string.Empty;
        public NotificationCategory Category { get; set; }
        public NotificationSeverity Severity { get; set; }
    }
}
