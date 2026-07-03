using Manuplan.NotificationAndTask.DTOs;

namespace Manuplan.NotificationAndTask.Services.Interfaces
{
    public interface INotificationService
    {
        Task CreateAsync(CreateNotificationDto dto);
        Task CreateForRoleAsync(CreateRoleNotificationDto dto, string iamToken);
        Task<IEnumerable<NotificationResponseDto>> GetMyNotificationsAsync(Guid userId);
        Task<int> GetUnreadCountAsync(Guid userId);
        Task MarkReadAsync(Guid notificationId, Guid userId);
        Task MarkAllReadAsync(Guid userId);
    }
}
