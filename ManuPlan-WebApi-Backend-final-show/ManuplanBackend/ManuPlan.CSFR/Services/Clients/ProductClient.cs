using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.CSFR.DTOs;
using Microsoft.AspNetCore.Http;

namespace ManuPlan.CSFR.Services.Clients
{
    public class ProductClient : IProductClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<ProductClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts =
            new() { PropertyNameCaseInsensitive = true };

        public ProductClient(HttpClient http, IHttpContextAccessor ctx, ILogger<ProductClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        public async Task<ExternalProductDto?> GetByIdAsync(Guid productId, CancellationToken ct = default)
        {
            try
            {
                ApplyAuthHeader();
                var resp = await _http.GetAsync($"manuplan/products/details/{productId}", ct);
                if (!resp.IsSuccessStatusCode)
                {
                    _logger.LogWarning("ProductClient.GetById {Id} failed: {Status}", productId, resp.StatusCode);
                    return null;
                }

                var body = await resp.Content.ReadAsStringAsync(ct);
                var env = JsonSerializer.Deserialize<ApiResponse<ExternalProductDto>>(body, JsonOpts);
                return env?.Data;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ProductClient.GetById {Id} threw", productId);
                return null;
            }
        }

        public async Task<bool> ExistsAsync(Guid productId, CancellationToken ct = default)
            => (await GetByIdAsync(productId, ct)) is not null;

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