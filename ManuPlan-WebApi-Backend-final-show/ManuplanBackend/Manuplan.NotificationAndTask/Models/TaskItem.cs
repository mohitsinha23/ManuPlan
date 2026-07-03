using Manuplan.NotificationAndTask.Enums;

namespace Manuplan.NotificationAndTask.Models
{
    public class TaskItem
    {
        public Guid TaskID         { get; set; }
        public Guid AssignedToID   { get; set; }
        public Guid AssignedByID   { get; set; }
        public string Title        { get; set; } = string.Empty;
        public string Description  { get; set; } = string.Empty;
        public string EntityID     { get; set; } = string.Empty;
        public TaskEntityType EntityType { get; set; }
        public TaskPriority Priority     { get; set; }
        public TaskCategory Category     { get; set; }
        public ManuTaskStatus Status     { get; set; }
        public DateTime? DueDate         { get; set; }
        public DateTime? CompletedAt     { get; set; }
        public string? CompletionNote    { get; set; }
        public DateTime CreatedAt        { get; set; }
    }
}
