using Moq;
using Xunit;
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
    public class ResourceAllocationServiceTests
    {
        private readonly Mock<
            IResourceAllocationRepository>
            _mockAllocRepo;
        private readonly Mock<IWorkCenterRepository>
            _mockWCRepo;
        private readonly ResourceAllocationService
            _service;

        public ResourceAllocationServiceTests()
        {
            _mockAllocRepo = new Mock<
                IResourceAllocationRepository > ();
            _mockWCRepo =
                new Mock<IWorkCenterRepository>();

            _service = new ResourceAllocationService(
                _mockAllocRepo.Object,
                _mockWCRepo.Object);
        }

        // ── CREATE — Happy Path ──
        [Fact]
        public async Task CreateAsync_ValidData_ReturnsAllocation()
        {
            // Arrange
            var workCenter = new WorkCenter
            {
                WorkCenterID = Guid.NewGuid(),
                Name = "Assembly Station",
                CapacityUnits = 16,
                Status = WorkCenterStatus.Active
            };

            var dto = new ResourceAllocationRequestDTO
            {
                WorkCenterID = workCenter
                    .WorkCenterID,
                WOID = Guid.NewGuid(),
                OpID = Guid.NewGuid(),
                StartAt = DateTime.UtcNow
                    .AddDays(1),
                EndAt = DateTime.UtcNow
                    .AddDays(1).AddHours(4),
                AllocatedHours = 4
            };

            _mockWCRepo.Setup(r =>
                r.GetByIdAsync(
                    workCenter.WorkCenterID))
                .ReturnsAsync(workCenter);

            _mockAllocRepo.Setup(r =>
                r.HasConflictAsync(
                    workCenter.WorkCenterID,
                    dto.StartAt.Value,
                    dto.EndAt.Value,
                    null))
                .ReturnsAsync(false);

            _mockAllocRepo.Setup(r =>
                r.CreateAsync(
                    It.IsAny<ResourceAllocation>()))
                .ReturnsAsync(
                    (ResourceAllocation a) =>
                    {
                        a.WorkCenter = workCenter;
                        return a;
                    });

            // Act
            var result = await _service
                .CreateAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Planned", result.Status);
            Assert.Equal("Assembly Station",
                result.WorkCenterName);
        }

        // ── CREATE — Conflict ──
        [Fact]
        public async Task CreateAsync_TimeSlotConflict_ThrowsConflictException()
        {
            // Arrange
            var workCenter = new WorkCenter
            {
                WorkCenterID = Guid.NewGuid(),
                Name = "Wood Cutting Machine",
                CapacityUnits = 8,
                Status = WorkCenterStatus.Active
            };

            var dto = new ResourceAllocationRequestDTO
            {
                WorkCenterID = workCenter
                    .WorkCenterID,
                WOID = Guid.NewGuid(),
                OpID = Guid.NewGuid(),
                StartAt = DateTime.UtcNow
                    .AddDays(1),
                EndAt = DateTime.UtcNow
                    .AddDays(1).AddHours(4),
                AllocatedHours = 4
            };

            _mockWCRepo.Setup(r =>
                r.GetByIdAsync(
                    workCenter.WorkCenterID))
                .ReturnsAsync(workCenter);

            _mockAllocRepo.Setup(r =>
                r.HasConflictAsync(
                    workCenter.WorkCenterID,
                    dto.StartAt.Value,
                    dto.EndAt.Value,
                    null))
                .ReturnsAsync(true);

            // Act & Assert
            await Assert.ThrowsAsync<
                ConflictException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── CREATE — Capacity Exceed ──
        [Fact]
        public async Task CreateAsync_ExceedsCapacity_ThrowsBusinessRuleException()
        {
            // Arrange
            var workCenter = new WorkCenter
            {
                WorkCenterID = Guid.NewGuid(),
                Name = "Quality Check",
                CapacityUnits = 8,
                Status = WorkCenterStatus.Active
            };

            var dto = new ResourceAllocationRequestDTO
            {
                WorkCenterID = workCenter
                    .WorkCenterID,
                WOID = Guid.NewGuid(),
                OpID = Guid.NewGuid(),
                StartAt = DateTime.UtcNow
                    .AddDays(1),
                EndAt = DateTime.UtcNow
                    .AddDays(1).AddHours(10),
                AllocatedHours = 10
            };

            _mockWCRepo.Setup(r =>
                r.GetByIdAsync(
                    workCenter.WorkCenterID))
                .ReturnsAsync(workCenter);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── UPDATE STATUS — Invalid Transition ──
        [Fact]
        public async Task UpdateStatusAsync_InvalidTransition_ThrowsBusinessRuleException()
        {
            // Arrange
            var allocation = new ResourceAllocation
            {
                AllocID = Guid.NewGuid(),
                Status = AllocationStatus.Planned
            };

            var dto = new UpdateAllocationStatusDTO
            {
                Status = AllocationStatus.Completed
            };

            _mockAllocRepo.Setup(r =>
                r.GetByIdAsync(allocation.AllocID))
                .ReturnsAsync(allocation);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .UpdateStatusAsync(
                        allocation.AllocID, dto));
        }

        // ── DELETE — Completed ──
        [Fact]
        public async Task DeleteAsync_CompletedAllocation_ThrowsBusinessRuleException()
        {
            // Arrange
            var allocation = new ResourceAllocation
            {
                AllocID = Guid.NewGuid(),
                Status = AllocationStatus.Completed
            };

            _mockAllocRepo.Setup(r =>
                r.GetByIdAsync(allocation.AllocID))
                .ReturnsAsync(allocation);

            // Act & Assert
            await Assert.ThrowsAsync<
                BusinessRuleException > (
                async () => await _service
                    .DeleteAsync(
                        allocation.AllocID));
        }
    }
}