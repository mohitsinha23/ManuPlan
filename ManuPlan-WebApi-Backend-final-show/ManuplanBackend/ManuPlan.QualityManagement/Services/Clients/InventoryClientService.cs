// Services/Clients/InventoryClientService.cs

using System.Net.Http.Json;
using ManuPlan.QualityManagement.Models.InterService;

namespace ManuPlan.QualityManagement.Services.Clients;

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

    public async Task<bool> ReleaseLotHoldAsync(InterServiceLotHoldDto dto)
    {
        _logger.LogInformation(
            "Calling Inventory service to release quality hold on lot {LotBatch}", dto.LotBatch);
        try
        {
            var content = JsonContent.Create(dto);
            var response = await _httpClient.PostAsync("/api/v1/inventory/lot-release", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Quality hold released successfully on lot {LotBatch}. StatusCode: {StatusCode}",
                    dto.LotBatch, (int)response.StatusCode);
                return true;
            }

            _logger.LogWarning(
                "Inventory service returned {StatusCode} when releasing quality hold on lot {LotBatch}",
                (int)response.StatusCode, dto.LotBatch);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to call Inventory /lot-release for lot {LotBatch}", dto.LotBatch);
            return false;
        }
    }

    public async Task<bool> PlaceLotHoldAsync(InterServiceLotHoldDto dto)
    {
        _logger.LogInformation(
            "Calling Inventory service to place quality hold on lot {LotBatch} (Product {ProductID})",
            dto.LotBatch, dto.ProductID);
        try
        {
            var content = JsonContent.Create(dto);
            var response = await _httpClient.PostAsync("/api/v1/inventory/lot-hold", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Quality hold placed successfully on lot {LotBatch}. StatusCode: {StatusCode}",
                    dto.LotBatch, (int)response.StatusCode);
                return true;
            }

            _logger.LogError(
                "Inventory service returned {StatusCode} when placing quality hold on lot {LotBatch}. Body: {Body}",
                (int)response.StatusCode, dto.LotBatch,
                await response.Content.ReadAsStringAsync());
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to call Inventory /lot-hold for lot {LotBatch} (Product {ProductID})",
                dto.LotBatch, dto.ProductID);
            return false;
        }
    }
}
