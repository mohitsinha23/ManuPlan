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
    public class WorkOperationServiceTests
    {
        private readonly Mock<IWorkOperationRepository>
            _mockOpRepo;
        private readonly Mock<IWorkOrderRepository>
            _mockWORepo;
        private readonly Mock<IGatewayHttpService>
            _mockGateway;
        private readonly Mock<IHttpContextAccessor>
            _mockAccessor;
        private readonly Mock<IConfiguration>
            _mockConfig;
        private readonly Mock<ILogger<
            WorkOperationService>>
            _mockLogger;
        private readonly WorkOperationService _service;

        public WorkOperationServiceTests()
        {
            _mockOpRepo =
                new Mock<IWorkOperationRepository>();
            _mockWORepo =
                new Mock<IWorkOrderRepository>();
            _mockGateway =
                new Mock<IGatewayHttpService>();
            _mockAccessor =
                new Mock<IHttpContextAccessor>();
            _mockConfig =
                new Mock<IConfiguration>();
            _mockLogger =
                new Mock<ILogger<
                    WorkOperationService>> ();

            _service = new WorkOperationService(
                _mockOpRepo.Object,
                _mockWORepo.Object,
                _mockGateway.Object,
                _mockAccessor.Object,
                _mockConfig.Object,
                _mockLogger.Object);
        }

        // ── CREATE — Draft WO ──
        [Fact]
        public async Task CreateAsync_DraftWorkOrder_ThrowsBusinessRuleException()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(a => a.HttpContext)
                .Returns(httpContext);

            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                Status = WorkOrderStatus.Draft
            };

            var dto = new WorkOperationRequestDTO
            {
                WOID = workOrder.WOID,
                OpSeq = 1,
                WorkCenterID = Guid.NewGuid(),
                PlannedStartAt = DateTime.UtcNow
                    .AddDays(1),
                PlannedEndAt = DateTime.UtcNow
                    .AddDays(1).AddHours(8)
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

        // ── CREATE — Duplicate OpSeq ──
        [Fact]
        public async Task CreateAsync_DuplicateOpSeq_ThrowsDuplicateEntryException()
        {
            // Arrange
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(a => a.HttpContext)
                .Returns(httpContext);

            var workOrder = new WorkOrder
            {
                WOID = Guid.NewGuid(),
                Status = WorkOrderStatus.Released
            };

            var dto = new WorkOperationRequestDTO
            {
                WOID = workOrder.WOID,
                OpSeq = 1,
                WorkCenterID = Guid.NewGuid(),
                PlannedStartAt = DateTime.UtcNow
                    .AddDays(1),
                PlannedEndAt = DateTime.UtcNow
                    .AddDays(1).AddHours(8)
            };

            _mockWORepo.Setup(r =>
                r.GetByIdAsync(workOrder.WOID))
                .ReturnsAsync(workOrder);

            _mockOpRepo.Setup(r =>
                r.IsDuplicateOpSeqAsync(
                    workOrder.WOID, 1))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<
                DuplicateEntryException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── UPDATE STATUS — InProgress → Completed ──
        [Fact]
        public async Task UpdateStatusAsync_ScrapQtyExceedsOutputQty_ThrowsBusinessRuleException()
        {
            // Arrange
            var operation = new WorkOperation
            {
                OpID = Guid.NewGuid(),
                Status = OperationStatus.InProgress
            };

            var dto = new UpdateWorkOperationStatusDTO
            {
                Status = OperationStatus.Completed,
                OutputQty = 50,
                ScrapQty = 100,
                ActualTime = 5
            };

            _mockOpRepo.Setup(r =>
                r.GetByIdAsync(operation.OpID))
                .ReturnsAsync(operation);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .UpdateStatusAsync(
                        operation.OpID, dto));
        }

        // ── UPDATE STATUS — Pending to InProgress ──
        [Fact]
        public async Task UpdateStatusAsync_PendingToInProgress_SetsStartAt()
        {
            // Arrange
            var operation = new WorkOperation
            {
                OpID = Guid.NewGuid(),
                WOID = Guid.NewGuid(),
                OpSeq = 1,
                WorkCenterID = Guid.NewGuid(),
                Status = OperationStatus.Pending
            };

            var dto = new UpdateWorkOperationStatusDTO
            {
                Status = OperationStatus.InProgress,
                OutputQty = 0,
                ScrapQty = 0,
                ActualTime = 0
            };

            _mockOpRepo.Setup(r =>
                r.GetByIdAsync(operation.OpID))
                .ReturnsAsync(operation);

            _mockOpRepo.Setup(r =>
                r.UpdateAsync(
                    It.IsAny<WorkOperation>()))
                .ReturnsAsync(
                    (WorkOperation o) => o);

            // Act
            var result = await _service
                .UpdateStatusAsync(
                    operation.OpID, dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("InProgress",
                result.Status);
            Assert.NotNull(result.StartAt);
        }
    }
}