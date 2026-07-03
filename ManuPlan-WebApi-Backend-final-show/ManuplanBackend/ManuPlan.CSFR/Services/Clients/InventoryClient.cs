using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.CSFR.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ManuPlan.CSFR.Services.Clients
{
    public class InventoryClient : IInventoryClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<InventoryClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts =
            new() { PropertyNameCaseInsensitive = true };

        public InventoryClient(HttpClient http, IHttpContextAccessor ctx, ILogger<InventoryClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        // Fetches all material movements and sums Quantity for those whose
        // Reason = WOIssue AND ReferenceID = woid.
        // The Inventory /movements endpoint returns ApiResponse-wrapped list.
        public async Task<decimal> GetTotalConsumedQtyForWoAsync(Guid woid, CancellationToken ct = default)
        {
            try
            {
                ApplyAuthHeader();
                // Note: there's no movement-filter-by-WOID endpoint, so we pull all
                // and filter client-side. Acceptable until volume grows.
                var resp = await _http.GetAsync("manuplan/inventory/movements", ct);
                if (!resp.IsSuccessStatusCode)
                {
                    _logger.LogWarning("InventoryClient.GetMovements failed: {Status}", resp.StatusCode);
                    return 0m;
                }

                var body = await resp.Content.ReadAsStringAsync(ct);
                var envelope = JsonSerializer.Deserialize<MovementListEnvelope>(body, JsonOpts);
                if (envelope?.Data is null) return 0m;

                return envelope.Data
                    .Where(m =>
                        m.ReferenceID == woid &&
                        string.Equals(m.Reason, "WOIssue", StringComparison.OrdinalIgnoreCase))
                    .Sum(m => m.Quantity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "InventoryClient.GetTotalConsumedQtyForWo threw for WO {WOID}", woid);
                return 0m;
            }
        }

        private void ApplyAuthHeader()
        {
            try
            {
                var authHeader = _ctx.HttpContext?.Request.Headers["Authorization"].ToString();
                var token = ExtractBearer(authHeader);

                if (token is not null)
                {
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    _logger.LogInformation("Applied JWT token to InventoryClient request");
                }
                else
                {
                    _logger.LogWarning("No authorization token found in HttpContext for InventoryClient");
                    _http.DefaultRequestHeaders.Authorization = null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error applying auth header in InventoryClient");
            }
        }

        private static string? ExtractBearer(string? header)
        {
            if (string.IsNullOrWhiteSpace(header)) return null;
            if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return header.Substring("Bearer ".Length).Trim();
            return header.Trim();
        }

        // Internal DTOs to deserialize Inventory's response
        private class MovementListEnvelope
        {
            public bool Success { get; set; }
            public string? Message { get; set; }
            public List<MovementItem>? Data { get; set; }
        }

        private class MovementItem
        {
            public int MoveID { get; set; }
            public Guid ProductID { get; set; }
            public string LotBatch { get; set; } = string.Empty;
            public decimal Quantity { get; set; }
            public string Reason { get; set; } = string.Empty;
            public Guid? ReferenceID { get; set; }
        }
    }
}
