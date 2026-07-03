using Moq;
using ManuPlan.WorkExecution.DTOs;
using ManuPlan.WorkExecution.Models;
using ManuPlan.WorkExecution.Helpers;
using ManuPlan.WorkExecution.Enums;
using ManuPlan.WorkExecution.Services
    .Implementations;
using ManuPlan.WorkExecution.Repositories
    .Interfaces;

namespace ManuPlan.WorkExecution.Tests
{
    public class ProductionLogServiceTests
    {
        private readonly Mock<IProductionLogRepository>
            _mockLogRepo;
        private readonly Mock<IWorkOrderRepository>
            _mockWORepo;
        private readonly Mock<IWorkOperationRepository>
            _mockOpRepo;
        private readonly ProductionLogService _service;

        public ProductionLogServiceTests()
        {
            _mockLogRepo =
                new Mock<IProductionLogRepository>();
            _mockWORepo =
                new Mock<IWorkOrderRepository>();
            _mockOpRepo =
                new Mock<IWorkOperationRepository>();

            _service = new ProductionLogService(
                _mockLogRepo.Object,
                _mockWORepo.Object,
                _mockOpRepo.Object);
        }

        // ── CREATE — Happy Path ──
        [Fact]
        public async Task CreateAsync_ValidData_ReturnsLog()
        {
            // Arrange
            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                Status = WorkOrderStatus.InProgress
            };

            var operation = new WorkOperation
            {
                OpID = Guid.NewGuid(),
                WOID = workOrder.WOID
            };

            var dto = new ProductionLogRequestDTO
            {
                WOID = workOrder.WOID,
                OpID = operation.OpID,
                EventType = EventType.Start,
                DetailsJSON =
                    "{\"message\": \"Started\"}",
                PerformedByFK = Guid.NewGuid()
            };

            _mockWORepo.Setup(r =>
                r.GetByIdAsync(workOrder.WOID))
                .ReturnsAsync(workOrder);

            _mockOpRepo.Setup(r =>
                r.GetByIdAsync(operation.OpID))
                .ReturnsAsync(operation);

            _mockLogRepo.Setup(r =>
                r.CreateAsync(
                    It.IsAny<ProductionLog>()))
                .ReturnsAsync(
                    (ProductionLog l) => l);

            // Act
            var result = await _service
                .CreateAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Start", result.EventType);
        }

        // ── CREATE — Closed WorkOrder ──
        [Fact]
        public async Task CreateAsync_ClosedWorkOrder_ThrowsBusinessRuleException()
        {
            // Arrange
            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                Status = WorkOrderStatus.Closed
            };

            var dto = new ProductionLogRequestDTO
            {
                WOID = workOrder.WOID,
                OpID = Guid.NewGuid(),
                EventType = EventType.Start,
                PerformedByFK = Guid.NewGuid()
            };

            _mockWORepo.Setup(r =>
                r.GetByIdAsync(workOrder.WOID))
                .ReturnsAsync(workOrder);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── CREATE — Operation Not Same WO ──
        [Fact]
        public async Task CreateAsync_OperationNotBelongToWorkOrder_ThrowsBusinessRuleException()
        {
            // Arrange
            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                Status = WorkOrderStatus.InProgress
            };

            var operation = new WorkOperation
            {
                OpID = Guid.NewGuid(),
                WOID = Guid.NewGuid()
                // ← Alag WOID!
            };

            var dto = new ProductionLogRequestDTO
            {
                WOID = workOrder.WOID,
                OpID = operation.OpID,
                EventType = EventType.Start,
                PerformedByFK = Guid.NewGuid()
            };

            _mockWORepo.Setup(r =>
                r.GetByIdAsync(workOrder.WOID))
                .ReturnsAsync(workOrder);

            _mockOpRepo.Setup(r =>
                r.GetByIdAsync(operation.OpID))
                .ReturnsAsync(operation);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .CreateAsync(dto));
        }
    }
}