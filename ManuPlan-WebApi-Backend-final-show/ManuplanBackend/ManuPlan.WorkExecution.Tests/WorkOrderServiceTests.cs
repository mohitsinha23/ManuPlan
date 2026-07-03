using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Enums;
using ManuPlan.WorkExecution.Helpers;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Repositories
    .Interfaces;
using ManuPlan.WorkExecution.Services
    .Implementations;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace ManuPlan.WorkExecution.Tests
{
    public class WorkOrderServiceTests
    {
        private readonly Mock<IWorkOrderRepository>
            _mockRepo;
        private readonly Mock<IGatewayHttpService>
            _mockGateway;
        private readonly Mock<IHttpContextAccessor>
            _mockAccessor;
        private readonly Mock<IConfiguration>
            _mockConfig;
        private readonly Mock<ILogger<WorkOrderService>>
            _mockLogger;
        private readonly WorkOrderService _service;

        public WorkOrderServiceTests()
        {
            _mockRepo =
                new Mock<IWorkOrderRepository>();
            _mockGateway =
                new Mock<IGatewayHttpService>();
            _mockAccessor =
                new Mock<IHttpContextAccessor>();
            _mockConfig =
                new Mock<IConfiguration>();
            _mockLogger =
                new Mock<ILogger<WorkOrderService>>();

            _service = new WorkOrderService(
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
            var orders = new List<WorkOrder>
            {
                new WorkOrder
                {
                    WOID = Guid.NewGuid(),
                    ProductID = Guid.NewGuid(),
                    BOMVersion = "v1.0",
                    RoutingVersion = "v1.0",
                    QtyPlanned = 500,
                    StartDate = DateTime.UtcNow
                        .AddDays(1),
                    DueDate = DateTime.UtcNow
                        .AddDays(30),
                    Status = WorkOrderStatus.Draft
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

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task GetByIdAsync_NotFound_ReturnsNull()
        {
            // Arrange
            _mockRepo.Setup(r =>
                r.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync((WorkOrder)null);

            // Act
            var result = await _service
                .GetByIdAsync(Guid.NewGuid());

            // Assert
            Assert.Null(result);
        }

        // ── CREATE — DueDate Before StartDate ──
        [Fact]
        public async Task CreateAsync_DueDateBeforeStartDate_ThrowsBusinessRuleException()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(a => a.HttpContext)
                .Returns(httpContext);

            var dto = new WorkOrderRequestDTO
            {
                ProductID = Guid.NewGuid(),
                BOMVersion = "v1.0",
                RoutingVersion = "v1.0",
                QtyPlanned = 500,
                StartDate = DateTime.UtcNow
                    .AddDays(10),
                DueDate = DateTime.UtcNow
                    .AddDays(5)
            };

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── UPDATE STATUS — Draft to Released ──
        [Fact]
        public async Task UpdateStatusAsync_DraftToReleased_SetsReleasedAt()
        {
            // Arrange
            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                ProductID = Guid.NewGuid(),
                BOMVersion = "v1.0",
                RoutingVersion = "v1.0",
                QtyPlanned = 500,
                StartDate = DateTime.UtcNow
                    .AddDays(1),
                DueDate = DateTime.UtcNow
                    .AddDays(30),
                Status = WorkOrderStatus.Draft
            };

            var dto = new UpdateWorkOrderStatusDTO
            {
                Status = WorkOrderStatus.Released
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(workOrder.WOID))
                .ReturnsAsync(workOrder);

            _mockRepo.Setup(r =>
                r.UpdateAsync(
                    It.IsAny<WorkOrder>()))
                .ReturnsAsync(
                    (WorkOrder w) => w);

            // Act
            var result = await _service
                .UpdateStatusAsync(
                    workOrder.WOID, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Released", result.Status);
            Assert.NotNull(result.ReleasedAt);
        }

        // ── UPDATE STATUS — Invalid Transition ──
        [Fact]
        public async Task UpdateStatusAsync_InvalidTransition_ThrowsBusinessRuleException()
        {
            // Arrange
            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                Status = WorkOrderStatus.Draft
            };

            var dto = new UpdateWorkOrderStatusDTO
            {
                Status = WorkOrderStatus.Completed
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(workOrder.WOID))
                .ReturnsAsync(workOrder);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .UpdateStatusAsync(
                        workOrder.WOID, dto));
        }

        // ── DELETE — Released WO ──
        [Fact]
        public async Task DeleteAsync_ReleasedWorkOrder_ThrowsBusinessRuleException()
        {
            // Arrange
            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                Status = WorkOrderStatus.Released
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(workOrder.WOID))
                .ReturnsAsync(workOrder);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .DeleteAsync(workOrder.WOID));
        }
    }
}