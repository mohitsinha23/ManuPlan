using Moq;
using ManuPlan.CapacityPlanning.DTOs;
using ManuPlan.CapacityPlanning.Models;
using ManuPlan.CapacityPlanning.Helpers;
using ManuPlan.CapacityPlanning.Enums;
using ManuPlan.CapacityPlanning.Services
    .Implementations;
using ManuPlan.CapacityPlanning.Repositories
    .Interfaces;

namespace ManuPlan.CapacityPlanning.Tests
{
    public class WorkCenterServiceTests
    {
        private readonly Mock<IWorkCenterRepository>
            _mockRepo;
        private readonly WorkCenterService _service;

        public WorkCenterServiceTests()
        {
            _mockRepo =
                new Mock<IWorkCenterRepository>();
            _service = new WorkCenterService(
                _mockRepo.Object);
        }

        // ── GET ALL ──
        [Fact]
        public async Task GetAllAsync_ReturnsData()
        {
            // Arrange
            var workCenters = new List<WorkCenter>
            {
                new WorkCenter
                {
                    WorkCenterID = Guid.NewGuid(),
                    Name = "Wood Cutting Machine",
                    Type = WorkCenterType.Machine,
                    CapacityUnits = 8,
                    ShiftPatternJSON =
                        "{\"shifts\": []}",
                    Location = "Building A",
                    Status = WorkCenterStatus.Active
                }
            };

            _mockRepo.Setup(r =>
                r.GetAllAsync())
                .ReturnsAsync(workCenters);

            // Act
            var result = await _service
                .GetAllAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
        }

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task GetByIdAsync_NotFound_ThrowsNotFoundException()
        {
            // Arrange
            _mockRepo.Setup(r =>
                r.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync((WorkCenter)null);

            // Act & Assert
            await Assert.ThrowsAsync<
                NotFoundException > (
                async () => await _service
                    .GetByIdAsync(Guid.NewGuid()));
        }

        // ── CREATE — Happy Path ──
        [Fact]
        public async Task CreateAsync_ValidData_ReturnsWorkCenter()
        {
            // Arrange
            var dto = new WorkCenterRequestDTO
            {
                Name = "Assembly Station",
                Type = WorkCenterType.Assembly,
                CapacityUnits = 16,
                ShiftPatternJSON =
                    "{\"shifts\": [{" +
                    "\"name\": \"Morning\"}]}",
                Location = "Building A, Bay 2"
            };

            _mockRepo.Setup(r =>
                r.IsNameExistsAsync(
                    dto.Name, null))
                .ReturnsAsync(false);

            _mockRepo.Setup(r =>
                r.CreateAsync(
                    It.IsAny<WorkCenter>()))
                .ReturnsAsync(
                    (WorkCenter w) => w);

            // Act
            var result = await _service
                .CreateAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Active", result.Status);
        }

        // ── CREATE — Duplicate Name ──
        [Fact]
        public async Task CreateAsync_DuplicateName_ThrowsDuplicateEntryException()
        {
            // Arrange
            var dto = new WorkCenterRequestDTO
            {
                Name = "Wood Cutting Machine",
                Type = WorkCenterType.Machine,
                CapacityUnits = 8,
                ShiftPatternJSON =
                    "{\"shifts\": []}",
                Location = "Building B"
            };

            _mockRepo.Setup(r =>
                r.IsNameExistsAsync(
                    dto.Name, null))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<
                DuplicateEntryException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── CREATE — Invalid JSON ──
        [Fact]
        public async Task CreateAsync_InvalidShiftPatternJSON_ThrowsBusinessRuleException()
        {
            // Arrange
            var dto = new WorkCenterRequestDTO
            {
                Name = "Paint Booth",
                Type = WorkCenterType.Paint,
                CapacityUnits = 8,
                ShiftPatternJSON =
                    "invalid json",
                Location = "Building B"
            };

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── DELETE — Active WorkCenter ──
        [Fact]
        public async Task DeleteAsync_ActiveWorkCenter_ThrowsBusinessRuleException()
        {
            // Arrange
            var workCenter = new WorkCenter
            {
                WorkCenterID = Guid.NewGuid(),
                Status = WorkCenterStatus.Active
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(
                    workCenter.WorkCenterID))
                .ReturnsAsync(workCenter);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .DeleteAsync(
                        workCenter.WorkCenterID));
        }
    }
}