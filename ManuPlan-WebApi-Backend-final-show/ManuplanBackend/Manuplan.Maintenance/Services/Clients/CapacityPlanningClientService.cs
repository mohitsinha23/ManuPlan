// Services/Clients/CapacityPlanningClientService.cs

using System.Net.Http.Json;

namespace ManuPlan.Maintenance.Services.Clients;

public class CapacityPlanningClientService : ICapacityPlanningClientService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CapacityPlanningClientService> _logger;

    public CapacityPlanningClientService(
        HttpClient httpClient,
        ILogger<CapacityPlanningClientService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public Task<bool> SetWorkCenterUnderMaintenanceAsync(Guid workCenterId)
        => UpdateStatusAsync(workCenterId, "UnderMaintenance");

    public Task<bool> SetWorkCenterActiveAsync(Guid workCenterId)
        => UpdateStatusAsync(workCenterId, "Active");

    // ------------------------------------------------------------------
    // PATCH /CapacityPlanning/WorkCenter/UpdateStatus/{id}
    // Body: { "Status": "<status>" }
    // ------------------------------------------------------------------
    private async Task<bool> UpdateStatusAsync(Guid workCenterId, string status)
    {
        _logger.LogInformation(
            "Calling CapacityPlanning: set WorkCenter {WCID} → {Status}",
            workCenterId, status);

        try
        {
            var url = $"/CapacityPlanning/WorkCenter/UpdateStatus/{workCenterId}";
            var payload = new { Status = status };
            var content = JsonContent.Create(payload);

            using var request = new HttpRequestMessage(HttpMethod.Patch, url) { Content = content };
            var response = await _httpClient.SendAsync(request);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "CapacityPlanning WorkCenter {WCID} status updated to {Status} successfully",
                    workCenterId, status);
                return true;
            }

            _logger.LogWarning(
                "CapacityPlanning returned {StatusCode} when updating WC {WCID} to {Status}",
                (int)response.StatusCode, workCenterId, status);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to call CapacityPlanning to update WC {WCID} to {Status}. " +
                "Maintenance state may be out of sync with capacity planner. " +
                "Manual update required.",
                workCenterId, status);
            return false;
        }
    }
}
