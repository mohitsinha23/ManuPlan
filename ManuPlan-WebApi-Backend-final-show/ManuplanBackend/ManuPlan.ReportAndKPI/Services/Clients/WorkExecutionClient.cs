using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.ReportAndKPI.DTOs;
using Microsoft.AspNetCore.Http;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public class WorkExecutionClient : IWorkExecutionClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<WorkExecutionClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        public WorkExecutionClient(HttpClient http, IHttpContextAccessor ctx, ILogger<WorkExecutionClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        public Task<List<WorkOrderMetricsDto>> GetWorkOrdersAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default)
            => GetListAsync<WorkOrderMetricsDto>("manuplan/workexecution/Metrics/workorders", productId, from, to, ct);

        public Task<List<OperationMetricsDto>> GetOperationsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default)
            => GetListAsync<OperationMetricsDto>("manuplan/workexecution/Metrics/operations", productId, from, to, ct);

        public Task<List<ProductionLogMetricsDto>> GetProductionLogsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default)
            => GetListAsync<ProductionLogMetricsDto>("manuplan/workexecution/Metrics/production-logs", productId, from, to, ct);

        private async Task<List<T>> GetListAsync<T>(string path, Guid? productId, DateTime from, DateTime to, CancellationToken ct)
        {
            var url = $"{path}?from={from:O}&to={to:O}";
            if (productId.HasValue) url += $"&productId={productId}";

            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            ApplyAuthHeader(req);

            var resp = await _http.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("WorkExecutionClient {Path} failed: {Status}", path, resp.StatusCode);
                throw new HttpRequestException($"WorkExecution service returned {(int)resp.StatusCode} for {path}");
            }

            var body = await resp.Content.ReadAsStringAsync(ct);
            var env = JsonSerializer.Deserialize<ApiResponse<List<T>>>(body, JsonOpts);
            return env?.Data ?? new List<T>();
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
