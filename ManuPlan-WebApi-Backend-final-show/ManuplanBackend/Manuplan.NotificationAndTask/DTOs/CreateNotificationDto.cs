using Manuplan.NotificationAndTask.Enums;

namespace Manuplan.NotificationAndTask.DTOs
{
    public class CreateNotificationDto
    {
        public Guid UserID   { get; set; }
        public string EntityID { get; set; } = string.Empty;
        public string Message  { get; set; } = string.Empty;
        public NotificationCategory Category { get; set; }
        public NotificationSeverity Severity { get; set; }
    }
}
