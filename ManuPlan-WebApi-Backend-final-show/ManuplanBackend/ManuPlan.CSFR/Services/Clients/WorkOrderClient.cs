using System.Net.Http.Headers;
using System.Text.Json;
using ManuPlan.CSFR.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ManuPlan.CSFR.Services.Clients
{
    public class WorkOrderClient : IWorkOrderClient
    {
        private readonly HttpClient _http;
        private readonly IHttpContextAccessor _ctx;
        private readonly ILogger<WorkOrderClient> _logger;
        private static readonly JsonSerializerOptions JsonOpts =
            new() { PropertyNameCaseInsensitive = true };

        public WorkOrderClient(HttpClient http, IHttpContextAccessor ctx, ILogger<WorkOrderClient> logger)
        {
            _http = http;
            _ctx = ctx;
            _logger = logger;
        }

        // WorkExecution returns the raw payload (no ApiResponse envelope), per WorkOrderController.GetById.
        public async Task<ExternalWorkOrderDto?> GetByIdAsync(Guid woid, CancellationToken ct = default)
        {
            try
            {
                ApplyAuthHeader();
                var resp = await _http.GetAsync($"manuplan/workexecution/WorkOrder/{woid}", ct);

                if (resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadAsStringAsync(ct);
                    return JsonSerializer.Deserialize<ExternalWorkOrderDto>(body, JsonOpts);
                }

                if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    _logger.LogInformation("WorkOrderClient: WO {Id} not found in WorkExecution", woid);
                    return null;
                }

                // Any other non-200 (401, 500, 503 …) must not be silently treated as "WO doesn't exist"
                var errorBody = await resp.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("WorkOrderClient.GetById {Id} failed: {Status} — {Body}", woid, resp.StatusCode, errorBody);
                throw new InvalidOperationException(
                    $"Unable to verify work order. Work Execution service returned {(int)resp.StatusCode}. Please try again later.");
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "WorkOrderClient.GetById {Id} threw unexpectedly", woid);
                throw new InvalidOperationException(
                    "Unable to reach the Work Execution service to validate the work order. Please try again later.", ex);
            }
        }

        public async Task<bool> ExistsAsync(Guid woid, CancellationToken ct = default)
            => (await GetByIdAsync(woid, ct)) is not null;

        private void ApplyAuthHeader()
        {
            try
            {
                var authHeader = _ctx.HttpContext?.Request.Headers["Authorization"].ToString();
                var token = ExtractBearer(authHeader);
                _http.DefaultRequestHeaders.Authorization = token is null
                    ? null
                    : new AuthenticationHeaderValue("Bearer", token);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error applying auth header in WorkOrderClient");
            }
        }

        private static string? ExtractBearer(string? header)
        {
            if (string.IsNullOrWhiteSpace(header)) return null;
            if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return header.Substring("Bearer ".Length).Trim();
            return header.Trim();
        }
    }
}
