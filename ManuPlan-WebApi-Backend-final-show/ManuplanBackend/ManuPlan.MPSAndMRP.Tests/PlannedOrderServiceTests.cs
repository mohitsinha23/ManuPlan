using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using ManuPlan.MPSAndMRP.Services.Implementations;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Tests
{
    public class PlannedOrderServiceTests
    {
        private readonly Mock<IPlannedOrderRepository>
            _mockRepo;
        private readonly Mock<IGatewayHttpService>
            _mockGateway;
        private readonly Mock<IHttpContextAccessor>
            _mockAccessor;
        private readonly Mock<IConfiguration>
            _mockConfig;
        private readonly Mock<ILogger<PlannedOrderService>> _mockLogger;
        private readonly PlannedOrderService _service;

        public PlannedOrderServiceTests()
        {
            _mockRepo =
                new Mock<IPlannedOrderRepository>();
            _mockGateway =
                new Mock<IGatewayHttpService>();
            _mockAccessor =
                new Mock<IHttpContextAccessor>();
            _mockConfig =
                new Mock<IConfiguration>();
            _mockLogger =
                new Mock<ILogger<PlannedOrderService>>();

            _service = new PlannedOrderService(
                _mockRepo.Object,
                _mockGateway.Object,
                _mockAccessor.Object,
                _mockConfig.Object,
                _mockLogger.Object);
        }

        // ── GET ALL ──
        [Fact]
        public async Task GetAllAsync_ReturnsData()
        {
            // Arrange
            var orders = new List<PlannedOrder>
            {
                new PlannedOrder
                {
                    PlanID = Guid.NewGuid(),
                    ProductID = Guid.NewGuid(),
                    Qty = 100,
                    Status = PlannedOrderStatus.Open,
                    SuggestedType =
                        SuggestedOrderType.PO
                }
            };

            _mockRepo.Setup(r =>
                r.GetAllAsync())
                .ReturnsAsync(orders);

            // Act
            var result = await _service
                .GetAllAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
        }

        // ── UPDATE STATUS — Happy Path ──
        [Fact]
        public async Task UpdateStatusAsync_ValidTransition_ReturnsUpdated()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(a => a.HttpContext)
                .Returns(httpContext);

            var order = new PlannedOrder
            {
                PlanID = Guid.NewGuid(),
                ProductID = Guid.NewGuid(),
                Qty = 100,
                RequiredDate = DateTime.UtcNow
                    .AddDays(30),
                Status = PlannedOrderStatus.Open,
                SuggestedType =
                    SuggestedOrderType.PO
                // ← PO hai WO nahi!
                // WorkOrder create nahi hoga!
            };

            var dto = new UpdatePlannedOrderDTO
            {
                Status = PlannedOrderStatus.Released,
                Priority = 1
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(order.PlanID))
                .ReturnsAsync(order);

            _mockRepo.Setup(r =>
                r.UpdateAsync(
                    It.IsAny<PlannedOrder>()))
                .ReturnsAsync(
                    (PlannedOrder o) => o);

            // Act
            var result = await _service
                .UpdateStatusAsync(
                    order.PlanID, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Released", result.Status);
        }

        // ── UPDATE STATUS — Invalid Transition ──
        [Fact]
        public async Task UpdateStatusAsync_InvalidTransition_ThrowsBusinessRuleException()
        {
            // Arrange
            var order = new PlannedOrder
            {
                PlanID = Guid.NewGuid(),
                Status = PlannedOrderStatus.Open
            };

            var dto = new UpdatePlannedOrderDTO
            {
                Status =
                    PlannedOrderStatus.Completed,
                Priority = 1
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(order.PlanID))
                .ReturnsAsync(order);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .UpdateStatusAsync(
                        order.PlanID, dto));
        }

        // ── DELETE — Completed Order ──
        [Fact]
        public async Task DeleteAsync_CompletedOrder_ThrowsBusinessRuleException()
        {
            // Arrange
            var order = new PlannedOrder
            {
                PlanID = Guid.NewGuid(),
                Status =
                    PlannedOrderStatus.Completed
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(order.PlanID))
                .ReturnsAsync(order);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .DeleteAsync(order.PlanID));
        }
    }
}