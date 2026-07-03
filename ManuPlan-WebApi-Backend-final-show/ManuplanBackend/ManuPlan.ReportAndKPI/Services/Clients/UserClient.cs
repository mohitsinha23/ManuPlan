using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.ReportAndKPI.DTOs;
using Microsoft.AspNetCore.Http;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public class UserClient : IUserClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<UserClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts =
            new() { PropertyNameCaseInsensitive = true };

        public UserClient(HttpClient http, IHttpContextAccessor ctx, ILogger<UserClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        public async Task<ExternalUserDto?> GetByIdAsync(Guid userId, CancellationToken ct = default)
        {
            try
            {
                ApplyAuthHeader();
                var resp = await _http.GetAsync($"manuplan/iam/users/details/{userId}", ct);
                if (!resp.IsSuccessStatusCode)
                {
                    _logger.LogWarning("UserClient.GetById {Id} failed: {Status}", userId, resp.StatusCode);
                    return null;
                }

                var body = await resp.Content.ReadAsStringAsync(ct);
                var env = JsonSerializer.Deserialize<ApiResponse<ExternalUserDto>>(body, JsonOpts);
                return env?.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UserClient.GetById {Id} threw", userId);
                return null;
            }
        }

        public async Task<bool> ExistsAsync(Guid userId, CancellationToken ct = default)
            => (await GetByIdAsync(userId, ct)) is not null;

        private void ApplyAuthHeader()
        {
            var token = ExtractBearer(_ctx.HttpContext?.Request.Headers["Authorization"].ToString());
            _http.DefaultRequestHeaders.Authorization = token is null
                ? null
                : new AuthenticationHeaderValue("Bearer", token);
        }

        private static string? ExtractBearer(string? header)
        {
            if (string.IsNullOrWhiteSpace(header)) return null;
            return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? header.Substring("Bearer ".Length).Trim()
                : header.Trim();
        }
    }
}