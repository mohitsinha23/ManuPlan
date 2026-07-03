using System.Net.Http.Headers;
using System.Text.Json;
using Manuplan.NotificationAndTask.DTOs;
using Manuplan.NotificationAndTask.Enums;
using Manuplan.NotificationAndTask.Helpers;
using Manuplan.NotificationAndTask.Models;
using Manuplan.NotificationAndTask.Repositories.Interfaces;
using Manuplan.NotificationAndTask.Services.Interfaces;

namespace Manuplan.NotificationAndTask.Services.Implementation
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository      _repo;
        private readonly IHttpClientFactory           _httpFactory;
        private readonly IConfiguration               _config;
        private readonly ILogger<NotificationService> _logger;
        private readonly IServiceScopeFactory         _scopeFactory;

        public NotificationService(
            INotificationRepository      repo,
            IHttpClientFactory           httpFactory,
            IConfiguration               config,
            ILogger<NotificationService> logger,
            IServiceScopeFactory         scopeFactory)
        {
            _repo         = repo;
            _httpFactory  = httpFactory;
            _config       = config;
            _logger       = logger;
            _scopeFactory = scopeFactory;
        }

        public async Task CreateAsync(CreateNotificationDto dto)
        {
            var notification = new Notification
            {
                UserID   = dto.UserID,
                EntityID = dto.EntityID,
                Message  = dto.Message,
                Category = dto.Category,
                Severity = dto.Severity,
            };
            await _repo.AddAsync(notification);
        }

        public async Task CreateForRoleAsync(CreateRoleNotificationDto dto, string iamToken)
        {
            try
            {
                var iamBase = _config["IamService:BaseUrl"] ?? "http://localhost:5001";
                var client  = _httpFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", iamToken);

                var response = await client.GetAsync($"{iamBase}/IAM/users/directory");
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Could not fetch users from IAM (HTTP {Status}). Role notification skipped.",
                        (int)response.StatusCode);
                    return;
                }

                var json    = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var parsed  = JsonSerializer.Deserialize<IamUsersResponse>(json, options);
                var users   = parsed?.Data ?? [];

                var targets = string.Equals(dto.TargetRole, "All", StringComparison.OrdinalIgnoreCase)
                    ? users.ToList()
                    : users
                        .Where(u => string.Equals(
                            u.Role, dto.TargetRole,
                            StringComparison.OrdinalIgnoreCase))
                        .ToList();

                _logger.LogInformation(
                    "Role notification: sending to {Count} users with role '{Role}'",
                    targets.Count, dto.TargetRole);

                foreach (var user in targets)
                {

                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider
                                   .GetRequiredService<INotificationRepository>();

                    var notification = new Notification
                    {
                        UserID   = user.UserId,
                        EntityID = dto.EntityID,
                        Message  = dto.Message,
                        Category = dto.Category,
                        Severity = dto.Severity,
                    };
                    await repo.AddAsync(notification);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error creating role notification for role '{Role}'", dto.TargetRole);
            }
        }

        public async Task<IEnumerable<NotificationResponseDto>> GetMyNotificationsAsync(Guid userId)
        {
            var list = await _repo.GetByUserIdAsync(userId);
            return list.Select(n => new NotificationResponseDto
            {
                NotificationID = n.NotificationID,
                EntityID       = n.EntityID,
                Message        = n.Message,
                Category       = n.Category.ToString(),
                Severity       = n.Severity.ToString(),
                Status         = n.Status.ToString(),
                CreatedAt      = n.CreatedAt,
                ReadAt         = n.ReadAt,
                IsRead         = n.ReadAt.HasValue,
            });
        }

        public async Task<int> GetUnreadCountAsync(Guid userId)
            => await _repo.GetUnreadCountAsync(userId);

        public async Task MarkReadAsync(Guid notificationId, Guid userId)
        {
            var n = await _repo.GetByIdAsync(notificationId);
            if (n == null || n.UserID != userId) return;
            n.Status = NotificationStatus.Read;
            n.ReadAt = DateTime.UtcNow;
            await _repo.UpdateAsync(n);
        }

        public async Task MarkAllReadAsync(Guid userId)
            => await _repo.MarkAllReadAsync(userId);
    }

}
