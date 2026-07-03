using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.ReportAndKPI.DTOs;
using Microsoft.AspNetCore.Http;

namespace ManuPlan.ReportAndKPI.Services.Clients
{
    public class QualityMetricsClient : IQualityMetricsClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<QualityMetricsClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

        public QualityMetricsClient(HttpClient http, IHttpContextAccessor ctx, ILogger<QualityMetricsClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        public Task<InspectionMetricsDto> GetInspectionMetricsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default)
            => GetAsync<InspectionMetricsDto>($"manuplan/quality/Metrics/inspections?from={from:O}&to={to:O}" + (productId.HasValue ? $"&productId={productId}" : ""), ct);

        public Task<NonConformanceMetricsDto> GetNonConformanceMetricsAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => GetAsync<NonConformanceMetricsDto>($"manuplan/quality/Metrics/non-conformances?from={from:O}&to={to:O}", ct);

        public Task<List<NonConformanceDetailDto>> GetNonConformanceDetailsAsync(Guid? productId, DateTime from, DateTime to, CancellationToken ct = default)
            => GetAsync<List<NonConformanceDetailDto>>($"manuplan/quality/Metrics/non-conformance-details?from={from:O}&to={to:O}" + (productId.HasValue ? $"&productId={productId}" : ""), ct);

        private async Task<T> GetAsync<T>(string path, CancellationToken ct) where T : class, new()
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, path);
            ApplyAuthHeader(req);

            var resp = await _http.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                _logger.LogWarning("QualityMetricsClient {Path} failed: {Status}", path, resp.StatusCode);
                throw new HttpRequestException($"Quality service returned {(int)resp.StatusCode} for {path}");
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
