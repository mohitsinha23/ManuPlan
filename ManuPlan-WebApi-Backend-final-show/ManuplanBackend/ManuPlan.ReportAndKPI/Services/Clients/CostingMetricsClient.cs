using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.ReportAndKPI.DTOs;
using Microsoft.AspNetCore.Http;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    // CSFR's CostingReportsController returns raw payload (no ApiResponse envelope),
    // so this client deserialises the response body directly into the metric DTO.
    public class CostingMetricsClient : ICostingMetricsClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<CostingMetricsClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        public CostingMetricsClient(HttpClient http, IHttpContextAccessor ctx, ILogger<CostingMetricsClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        public Task<ScrapRateMetricsDto> GetScrapRateAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => GetAsync<ScrapRateMetricsDto>($"manuplan/costing/CostingReports/scrap-rate?from={from:O}&to={to:O}", ct);

        public Task<CostSummaryMetricsDto> GetCostSummaryAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => GetAsync<CostSummaryMetricsDto>($"manuplan/costing/CostingReports/cost-summary?from={from:O}&to={to:O}", ct);

        private async Task<T> GetAsync<T>(string path, CancellationToken ct) where T : class, new()
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, path);
            ApplyAuthHeader(req);

            var resp = await _http.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("CostingMetricsClient {Path} failed: {Status}", path, resp.StatusCode);
                throw new HttpRequestException($"Costing service returned {(int)resp.StatusCode} for {path}");
            }

            var body = await resp.Content.ReadAsStringAsync(ct);
            return JsonSerializer.Deserialize<T>(body, JsonOpts) ?? new T();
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
