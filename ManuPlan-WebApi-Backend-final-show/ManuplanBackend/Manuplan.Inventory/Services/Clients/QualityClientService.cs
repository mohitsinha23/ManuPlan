// Services/Clients/QualityClientService.cs

using System.Net.Http.Json;
using ManuPlan.Inventory.Models.InterService;

namespace ManuPlan.Inventory.Services.Clients;

public class QualityClientService : IQualityClientService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<QualityClientService> _logger;

    public QualityClientService(HttpClient httpClient, ILogger<QualityClientService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> CreateNonConformanceAsync(InterServiceNonConformanceDto dto)
    {
        _logger.LogInformation(
            "Calling Quality service to create NonConformance for lot at location {Description}",
            dto.Description);
        try
        {
            var content = JsonContent.Create(dto);
            var response = await _httpClient.PostAsync("/api/quality/NonConformance", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Quality service NonConformance created successfully. StatusCode: {StatusCode}",
                    (int)response.StatusCode);
                return true;
            }

            _logger.LogWarning(
                "Quality service returned {StatusCode} when creating NonConformance",
                (int)response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to call Quality service to create NonConformance");
            return false;
        }
    }
}
