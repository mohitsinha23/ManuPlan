using Manuplan.NotificationAndTask.Enums;

namespace Manuplan.NotificationAndTask.DTOs
{
    public class CreateTaskDto
    {
        public Guid AssignedToID   { get; set; }
        public Guid AssignedByID   { get; set; }
        public string Title        { get; set; } = string.Empty;
        public string Description  { get; set; } = string.Empty;
        public string EntityID     { get; set; } = string.Empty;
        public TaskEntityType EntityType { get; set; }
        public TaskPriority Priority     { get; set; }
        public TaskCategory Category     { get; set; }
        public DateTime? DueDate         { get; set; }
    }
}
