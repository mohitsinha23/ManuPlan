using Manuplan.NotificationAndTask.Enums;

namespace Manuplan.NotificationAndTask.Models
{
    public class Notification
    {
        public Guid NotificationID { get; set; }
        public Guid UserID         { get; set; }
        public string EntityID     { get; set; } = string.Empty;
        public string Message      { get; set; } = string.Empty;
        public NotificationCategory Category { get; set; }
        public NotificationSeverity Severity { get; set; }
        public DateTime CreatedAt  { get; set; }
        public DateTime? ReadAt    { get; set; }
        public NotificationStatus Status { get; set; }
    }
}
