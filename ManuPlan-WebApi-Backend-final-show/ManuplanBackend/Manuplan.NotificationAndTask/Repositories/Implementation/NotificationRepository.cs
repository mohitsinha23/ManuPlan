using Manuplan.NotificationAndTask.Data;
using Manuplan.NotificationAndTask.Enums;
using Manuplan.NotificationAndTask.Models;
using Manuplan.NotificationAndTask.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Manuplan.NotificationAndTask.Repositories.Implementation
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly NotificationDbContext _ctx;

        public NotificationRepository(NotificationDbContext ctx)
        {
            _ctx = ctx;
        }

        public async Task AddAsync(Notification notification)
        {
            notification.NotificationID = Guid.NewGuid();
            notification.CreatedAt      = DateTime.UtcNow;
            notification.Status         = NotificationStatus.Unread;
            await _ctx.Notifications.AddAsync(notification);
            await _ctx.SaveChangesAsync();
        }

        public async Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId)
            => await _ctx.Notifications
                .Where(n => n.UserID == userId && n.Status != NotificationStatus.Archived)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

        public async Task<int> GetUnreadCountAsync(Guid userId)
            => await _ctx.Notifications
                .CountAsync(n => n.UserID == userId && n.Status == NotificationStatus.Unread);

        public async Task<Notification?> GetByIdAsync(Guid id)
            => await _ctx.Notifications.FindAsync(id);

        public async Task UpdateAsync(Notification notification)
        {
            _ctx.Notifications.Update(notification);
            await _ctx.SaveChangesAsync();
        }

        public async Task MarkAllReadAsync(Guid userId)
        {
            var unread = await _ctx.Notifications
                .Where(n => n.UserID == userId && n.Status == NotificationStatus.Unread)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.Status = NotificationStatus.Read;
                n.ReadAt = DateTime.UtcNow;
            }
            await _ctx.SaveChangesAsync();
        }
    }
}
