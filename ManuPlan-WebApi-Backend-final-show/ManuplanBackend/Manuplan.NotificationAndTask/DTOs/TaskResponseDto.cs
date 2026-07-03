namespace Manuplan.NotificationAndTask.DTOs
{
    public class TaskResponseDto
    {
        public Guid TaskID         { get; set; }
        public Guid AssignedToID   { get; set; }
        public Guid AssignedByID   { get; set; }
        public string Title        { get; set; } = string.Empty;
        public string Description  { get; set; } = string.Empty;
        public string EntityID     { get; set; } = string.Empty;
        public string EntityType   { get; set; } = string.Empty;
        public string Priority     { get; set; } = string.Empty;
        public string Category     { get; set; } = string.Empty;
        public string Status       { get; set; } = string.Empty;
        public DateTime? DueDate   { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? CompletionNote { get; set; }
        public DateTime CreatedAt  { get; set; }
        public bool IsOverdue      { get; set; }
    }
}
