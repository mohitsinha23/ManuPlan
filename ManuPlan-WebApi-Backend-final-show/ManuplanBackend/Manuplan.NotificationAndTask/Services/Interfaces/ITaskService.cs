using Manuplan.NotificationAndTask.DTOs;

namespace Manuplan.NotificationAndTask.Services.Interfaces
{
    public interface ITaskService
    {
        Task CreateAsync(CreateTaskDto dto);
        Task CreateForRoleAsync(CreateRoleTaskDto dto, string iamToken);
        Task<IEnumerable<TaskResponseDto>> GetMyTasksAsync(Guid userId);
        Task<int> GetPendingCountAsync(Guid userId);
        Task StartAsync(Guid taskId, Guid userId);
        Task CompleteAsync(Guid taskId, Guid userId, string? note);
        Task CancelAsync(Guid taskId, Guid userId);
    }
}
