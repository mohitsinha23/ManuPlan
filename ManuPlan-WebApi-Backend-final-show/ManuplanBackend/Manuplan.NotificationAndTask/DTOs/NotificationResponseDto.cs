namespace Manuplan.NotificationAndTask.DTOs
{
    public class NotificationResponseDto
    {
        public Guid NotificationID { get; set; }
        public string EntityID     { get; set; } = string.Empty;
        public string Message      { get; set; } = string.Empty;
        public string Category     { get; set; } = string.Empty;
        public string Severity     { get; set; } = string.Empty;
        public string Status       { get; set; } = string.Empty;
        public DateTime CreatedAt  { get; set; }
        public DateTime? ReadAt    { get; set; }
        public bool IsRead         { get; set; }
    }
}
