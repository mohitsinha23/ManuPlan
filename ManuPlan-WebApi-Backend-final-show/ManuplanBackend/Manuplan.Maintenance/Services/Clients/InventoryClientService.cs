// Services/Clients/InventoryClientService.cs

using System.Net.Http.Json;
using ManuPlan.Maintenance.Models.InterService;

namespace ManuPlan.Maintenance.Services.Clients;

public class InventoryClientService : IInventoryClientService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<InventoryClientService> _logger;

    public InventoryClientService(HttpClient httpClient, ILogger<InventoryClientService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> CreateMaterialMovementAsync(InterServiceMaterialMovementDto dto)
    {
        _logger.LogInformation(
            "Calling Inventory service to create MaterialMovement for lot {LotBatch}",
            dto.LotBatch);
        try
        {
            var content = JsonContent.Create(dto);
            var response = await _httpClient.PostAsync("/api/v1/inventory/movements", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Inventory service MaterialMovement created successfully. StatusCode: {StatusCode}",
                    (int)response.StatusCode);
                return true;
            }

            _logger.LogWarning(
                "Inventory service returned {StatusCode} when creating MaterialMovement for lot {LotBatch}",
                (int)response.StatusCode, dto.LotBatch);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to call Inventory service to create MaterialMovement for lot {LotBatch}",
                dto.LotBatch);
            return false;
        }
    }
}
