using Manuplan.NotificationAndTask.Data;
using Manuplan.NotificationAndTask.Enums;
using Manuplan.NotificationAndTask.Models;
using Manuplan.NotificationAndTask.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Manuplan.NotificationAndTask.Repositories.Implementation
{
    public class TaskRepository : ITaskRepository
    {
        private readonly NotificationDbContext _ctx;

        public TaskRepository(NotificationDbContext ctx)
        {
            _ctx = ctx;
        }

        public async Task AddAsync(TaskItem task)
        {
            task.TaskID    = Guid.NewGuid();
            task.CreatedAt = DateTime.UtcNow;
            task.Status    = ManuTaskStatus.Pending;
            await _ctx.Tasks.AddAsync(task);
            await _ctx.SaveChangesAsync();
        }

        public async Task<IEnumerable<TaskItem>> GetByAssignedToAsync(Guid userId)
            => await _ctx.Tasks
                .Where(t => t.AssignedToID == userId && t.Status != ManuTaskStatus.Cancelled)
                .OrderBy(t => t.Status == ManuTaskStatus.Pending ? 0 : t.Status == ManuTaskStatus.InProgress ? 1 : 2)
                .ThenByDescending(t => t.CreatedAt)
                .ToListAsync();

        public async Task<int> GetPendingCountAsync(Guid userId)
            => await _ctx.Tasks
                .CountAsync(t => t.AssignedToID == userId
                    && (t.Status == ManuTaskStatus.Pending || t.Status == ManuTaskStatus.InProgress));

        public async Task<TaskItem?> GetByIdAsync(Guid id)
            => await _ctx.Tasks.FindAsync(id);

        public async Task UpdateAsync(TaskItem task)
        {
            _ctx.Tasks.Update(task);
            await _ctx.SaveChangesAsync();
        }
    }
}
