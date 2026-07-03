// Services/Clients/MaintenanceClientService.cs

using System.Net.Http.Json;
using ManuPlan.QualityManagement.Models.InterService;

namespace ManuPlan.QualityManagement.Services.Clients;

public class MaintenanceClientService : IMaintenanceClientService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MaintenanceClientService> _logger;

    public MaintenanceClientService(HttpClient httpClient, ILogger<MaintenanceClientService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> CreateMaintenanceWOAsync(InterServiceMaintenanceWODto dto)
    {
        _logger.LogInformation(
            "Calling Maintenance service to create MaintenanceWO for WorkCenter {WorkCenterID}",
            dto.WorkCenterID);
        try
        {
            var content = JsonContent.Create(dto);
            var response = await _httpClient.PostAsync("/api/v1/maintenance/work-orders", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Maintenance service MaintenanceWO created successfully. StatusCode: {StatusCode}",
                    (int)response.StatusCode);
                return true;
            }

            _logger.LogWarning(
                "Maintenance service returned {StatusCode} when creating MaintenanceWO for WorkCenter {WorkCenterID}",
                (int)response.StatusCode, dto.WorkCenterID);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to call Maintenance service to create MaintenanceWO for WorkCenter {WorkCenterID}",
                dto.WorkCenterID);
            return false;
        }
    }
}
