using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.ReportAndKPI.DTOs;
using Microsoft.AspNetCore.Http;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public class InventoryMetricsClient : IInventoryMetricsClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<InventoryMetricsClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        public InventoryMetricsClient(HttpClient http, IHttpContextAccessor ctx, ILogger<InventoryMetricsClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        public Task<List<InventoryLevelDto>> GetInventoryLevelsAsync(DateTime? asOfDate, CancellationToken ct = default)
        {
            var url = "manuplan/inventory/metrics/levels";
            if (asOfDate.HasValue) url += $"?asOfDate={asOfDate.Value:O}";
            return GetAsync<List<InventoryLevelDto>>(url, ct);
        }

        public Task<MaterialMovementMetricsDto> GetMovementMetricsAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => GetAsync<MaterialMovementMetricsDto>($"manuplan/inventory/metrics/movements?from={from:O}&to={to:O}", ct);

        public Task<List<CycleCountMetricsDto>> GetCycleCountsAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => GetAsync<List<CycleCountMetricsDto>>($"manuplan/inventory/metrics/cycle-counts?from={from:O}&to={to:O}", ct);

        private async Task<T> GetAsync<T>(string path, CancellationToken ct) where T : class, new()
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, path);
            ApplyAuthHeader(req);

            var resp = await _http.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("InventoryMetricsClient {Path} failed: {Status}", path, resp.StatusCode);
                throw new HttpRequestException($"Inventory service returned {(int)resp.StatusCode} for {path}");
            }

            var body = await resp.Content.ReadAsStringAsync(ct);
            var env = JsonSerializer.Deserialize<ApiResponse<T>>(body, JsonOpts);
            return env?.Data ?? new T();
        }

        private void ApplyAuthHeader(HttpRequestMessage req)
        {
            var token = ExtractBearer(_ctx.HttpContext?.Request.Headers["Authorization"].ToString());
            if (token is not null)
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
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
