using Manuplan.NotificationAndTask.Enums;
using Manuplan.NotificationAndTask.Models;

namespace Manuplan.NotificationAndTask.Repositories.Interfaces
{
    public interface ITaskRepository
    {
        Task AddAsync(TaskItem task);
        Task<IEnumerable<TaskItem>> GetByAssignedToAsync(Guid userId);
        Task<int> GetPendingCountAsync(Guid userId);
        Task<TaskItem?> GetByIdAsync(Guid id);
        Task UpdateAsync(TaskItem task);
    }
}
