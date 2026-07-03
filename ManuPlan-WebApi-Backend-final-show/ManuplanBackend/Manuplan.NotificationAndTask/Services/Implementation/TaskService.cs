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
    public class TaskService : ITaskService
    {
        private readonly ITaskRepository         _repo;
        private readonly IHttpClientFactory      _httpFactory;
        private readonly IConfiguration          _config;
        private readonly ILogger<TaskService>    _logger;
        private readonly IServiceScopeFactory    _scopeFactory;

        public TaskService(
            ITaskRepository      repo,
            IHttpClientFactory   httpFactory,
            IConfiguration       config,
            ILogger<TaskService> logger,
            IServiceScopeFactory scopeFactory)
        {
            _repo         = repo;
            _httpFactory  = httpFactory;
            _config       = config;
            _logger       = logger;
            _scopeFactory = scopeFactory;
        }

        public async Task CreateAsync(CreateTaskDto dto)
        {
            var task = new TaskItem
            {
                AssignedToID = dto.AssignedToID,
                AssignedByID = dto.AssignedByID,
                Title        = dto.Title,
                Description  = dto.Description,
                EntityID     = dto.EntityID,
                EntityType   = dto.EntityType,
                Priority     = dto.Priority,
                Category     = dto.Category,
                DueDate      = dto.DueDate,
            };
            await _repo.AddAsync(task);
        }

        public async Task CreateForRoleAsync(CreateRoleTaskDto dto, string iamToken)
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
                        "Could not fetch users from IAM (HTTP {Status}). Role task skipped.",
                        (int)response.StatusCode);
                    return;
                }

                var json    = await response.Content.ReadAsStringAsync();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var parsed  = JsonSerializer.Deserialize<IamUsersResponse>(json, options);
                var users   = parsed?.Data ?? [];

                var targets = users
                    .Where(u => string.Equals(u.Role, dto.TargetRole, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                _logger.LogInformation(
                    "Role task: assigning to {Count} users with role '{Role}'",
                    targets.Count, dto.TargetRole);

                foreach (var user in targets)
                {

                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider
                                   .GetRequiredService<ITaskRepository>();

                    var task = new TaskItem
                    {
                        AssignedToID = user.UserId,
                        AssignedByID = dto.AssignedByID,
                        Title        = dto.Title,
                        Description  = dto.Description,
                        EntityID     = dto.EntityID,
                        EntityType   = dto.EntityType,
                        Priority     = dto.Priority,
                        Category     = dto.Category,
                        DueDate      = dto.DueDate,
                    };
                    await repo.AddAsync(task);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error creating role task for role '{Role}'", dto.TargetRole);
            }
        }

        public async Task<IEnumerable<TaskResponseDto>> GetMyTasksAsync(Guid userId)
        {
            var list = await _repo.GetByAssignedToAsync(userId);
            return list.Select(Map);
        }

        public async Task<int> GetPendingCountAsync(Guid userId)
            => await _repo.GetPendingCountAsync(userId);

        public async Task StartAsync(Guid taskId, Guid userId)
        {
            var t = await _repo.GetByIdAsync(taskId);
            if (t == null || t.AssignedToID != userId) return;
            if (t.Status != ManuTaskStatus.Pending) return;
            t.Status = ManuTaskStatus.InProgress;
            await _repo.UpdateAsync(t);
        }

        public async Task CompleteAsync(Guid taskId, Guid userId, string? note)
        {
            var t = await _repo.GetByIdAsync(taskId);
            if (t == null || t.AssignedToID != userId) return;
            if (t.Status == ManuTaskStatus.Completed || t.Status == ManuTaskStatus.Cancelled) return;
            t.Status         = ManuTaskStatus.Completed;
            t.CompletedAt    = DateTime.UtcNow;
            t.CompletionNote = note;
            await _repo.UpdateAsync(t);
        }

        public async Task CancelAsync(Guid taskId, Guid userId)
        {
            var t = await _repo.GetByIdAsync(taskId);
            if (t == null || t.AssignedToID != userId) return;
            if (t.Status == ManuTaskStatus.Completed) return;
            t.Status = ManuTaskStatus.Cancelled;
            await _repo.UpdateAsync(t);
        }

        private static TaskResponseDto Map(TaskItem t) => new()
        {
            TaskID         = t.TaskID,
            AssignedToID   = t.AssignedToID,
            AssignedByID   = t.AssignedByID,
            Title          = t.Title,
            Description    = t.Description,
            EntityID       = t.EntityID,
            EntityType     = t.EntityType.ToString(),
            Priority       = t.Priority.ToString(),
            Category       = t.Category.ToString(),
            Status         = t.Status.ToString(),
            DueDate        = t.DueDate,
            CompletedAt    = t.CompletedAt,
            CompletionNote = t.CompletionNote,
            CreatedAt      = t.CreatedAt,
            IsOverdue      = t.DueDate.HasValue
                             && t.DueDate.Value < DateTime.UtcNow
                             && t.Status == ManuTaskStatus.Pending,
        };
    }

}
