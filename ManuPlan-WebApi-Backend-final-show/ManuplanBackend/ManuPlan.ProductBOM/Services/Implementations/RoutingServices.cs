using System.Text.Json;
using ManuPlan.ProductBOM.DTOs;
using ManuPlan.ProductBOM.Enums;
using ManuPlan.ProductBOM.Models;
using ManuPlan.ProductBOM.Repositories.Interfaces;
using ManuPlan.ProductBOM.Services.Clients;
using ManuPlan.ProductBOM.Services.Interfaces;
using ManuPlan.ProductBOM.Helpers;

namespace ManuPlan.ProductBOM.Services.Implementations
{
    public class RoutingService : IRoutingService
    {
        private readonly IRoutingRepository _routingRepository;
        private readonly IProductRepository _productRepository;
        private readonly IAuditService      _audit;

        public RoutingService(IRoutingRepository routingRepository, IProductRepository productRepository, IAuditService audit)
        {
            _routingRepository = routingRepository;
            _productRepository = productRepository;
            _audit             = audit;
        }

        public async Task<IEnumerable<RoutingResponseDto>> GetAllRoutingsAsync()
        {
            var routings = await _routingRepository.GetAllAsync();
            return routings.Select(r => new RoutingResponseDto
            {
                RoutingID = r.RoutingID,
                ProductID = r.ProductID,
                ProductTitle = r.Product?.Title,
                ProductSKU = r.Product?.SKU,
                Version = r.Version,
                Operations = JsonSerializer.Deserialize<List<RoutingOperation>>(r.OperationsJSON) ?? new List<RoutingOperation>(),
                Status = r.Status,
                CreatedAt = r.CreatedAt
            });
        }

        public async Task<RoutingResponseDto?> GetRoutingByIdAsync(Guid id)
        {
            var routing = await _routingRepository.GetByIdAsync(id);
            if (routing == null) return null;
            return new RoutingResponseDto
            {
                RoutingID = routing.RoutingID,
                ProductID = routing.ProductID,
                ProductTitle = routing.Product?.Title,
                ProductSKU = routing.Product?.SKU,
                Version = routing.Version,
                Operations = JsonSerializer.Deserialize<List<RoutingOperation>>(routing.OperationsJSON) ?? new List<RoutingOperation>(),
                Status = routing.Status,
                CreatedAt = routing.CreatedAt
            };
        }

        public async Task<IEnumerable<RoutingResponseDto>> GetRoutingsByProductIdAsync(Guid productId)
        {
            var routings = await _routingRepository.GetByProductIdAsync(productId);
            return routings.Select(r => new RoutingResponseDto
            {
                RoutingID = r.RoutingID,
                ProductID = r.ProductID,
                ProductTitle = r.Product?.Title,
                ProductSKU = r.Product?.SKU,
                Version = r.Version,
                Operations = JsonSerializer.Deserialize<List<RoutingOperation>>(r.OperationsJSON) ?? new List<RoutingOperation>(),
                Status = r.Status,
                CreatedAt = r.CreatedAt
            });
        }

        public async Task AddRoutingAsync(CreateRoutingDto dto)
        {
            var product = await _productRepository.GetByIdAsync(dto.ProductID);
            if (product == null)
                throw new NotFoundException(ErrorMessages.ProductNotFound);

            var existing = await _routingRepository.GetByProductIdAsync(dto.ProductID);
            if (existing.Any(r => r.Version == dto.Version))
                throw new ConflictException(ErrorMessages.RoutingVersionExists);

            var routing = new Routing
            {
                RoutingID = Guid.NewGuid(),
                ProductID = dto.ProductID,
                Version = dto.Version,
                OperationsJSON = JsonSerializer.Serialize(dto.Operations),
                Status = RoutingStatus.Active,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _routingRepository.AddAsync(routing);

            _audit.Log(
                AuditService.Actions.Created,
                AuditService.Resources.Routing,
                routing.RoutingID.ToString(),
                new { routing.ProductID, routing.Version, operationCount = dto.Operations.Count, status = routing.Status.ToString() });
        }

        public async Task UpdateRoutingAsync(Guid id, CreateRoutingDto dto)
        {
            var existing = await _routingRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.RoutingNotFound);

            existing.Version = dto.Version;
            existing.OperationsJSON = JsonSerializer.Serialize(dto.Operations);
            existing.UpdatedAt = DateTime.UtcNow;

            await _routingRepository.UpdateAsync(existing);

            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.Routing,
                id.ToString(),
                new { existing.ProductID, newVersion = dto.Version, operationCount = dto.Operations.Count });
        }

        public async Task UpdateRoutingStatusAsync(Guid id, UpdateRoutingStatusDto dto)
        {
            var existing = await _routingRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.RoutingNotFound);

            var oldStatus = existing.Status;

            existing.Status = dto.Status;
            existing.UpdatedAt = DateTime.UtcNow;

            await _routingRepository.UpdateAsync(existing);

            _audit.Log(
                AuditService.Actions.Updated,
                AuditService.Resources.Routing,
                id.ToString(),
                new { oldStatus = oldStatus.ToString(), newStatus = dto.Status.ToString() });
        }

        public async Task DeleteRoutingAsync(Guid id)
        {
            var existing = await _routingRepository.GetByIdAsync(id);
            if (existing == null)
                throw new NotFoundException(ErrorMessages.RoutingNotFound);

            _audit.Log(
                AuditService.Actions.Deleted,
                AuditService.Resources.Routing,
                id.ToString(),
                new { existing.ProductID, existing.Version });

            await _routingRepository.DeleteAsync(id);
        }
    }
}