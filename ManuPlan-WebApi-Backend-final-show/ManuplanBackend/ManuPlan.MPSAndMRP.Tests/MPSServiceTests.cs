using Moq;
using ManuPlan.MPSAndMRP.DTOs;
using ManuPlan.MPSAndMRP.Models;
using ManuPlan.MPSAndMRP.Helpers;
using ManuPlan.MPSAndMRP.Services.Implementations;
using ManuPlan.MPSAndMRP.Repositories.Interfaces;
using PlanningService.Enums;

namespace ManuPlan.MPSAndMRP.Tests
{
    public class MPSServiceTests
    {
        private readonly Mock<IMPSRepository>
            _mockRepo;
        private readonly MPSService _service;

        public MPSServiceTests()
        {
            _mockRepo = new Mock<IMPSRepository>();
            _service = new MPSService(
                _mockRepo.Object);
        }

        // ── GET ALL ──
        [Fact]
        public async Task GetAllAsync_ReturnsData()
        {
            // Arrange
            var mpsList = new List<MPS>
            {
                new MPS
                {
                    MPSID = Guid.NewGuid(),
                    ProductID = Guid.NewGuid(),
                    PeriodStart = DateTime.UtcNow,
                    PeriodEnd = DateTime.UtcNow
                        .AddDays(30),
                    DemandPlanJSON =
                        "{\"week1\": 100}",
                    CreatedBy = Guid.NewGuid(),
                    Status = MPSStatus.Draft
                }
            };

            _mockRepo.Setup(r =>
                r.GetAllAsync())
                .ReturnsAsync(mpsList);

            // Act
            var result = await _service
                .GetAllAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
        }

        // ── CREATE — Happy Path ──
        [Fact]
        public async Task CreateAsync_ValidData_ReturnsMPS()
        {
            // Arrange
            var dto = new MPSRequestDTO
            {
                ProductID = Guid.NewGuid(),
                PeriodStart = DateTime.UtcNow
                    .AddDays(1),
                PeriodEnd = DateTime.UtcNow
                    .AddDays(30),
                DemandPlanJSON = "{\"week1\": 100}"
            };

            _mockRepo.Setup(r =>
                r.GetByProductAndPeriodAsync(
                    dto.ProductID.Value,
                    dto.PeriodStart.Value,
                    dto.PeriodEnd.Value))
                .ReturnsAsync((MPS)null);

            _mockRepo.Setup(r =>
                r.CreateAsync(It.IsAny<MPS>()))
                .ReturnsAsync((MPS mps) => mps);

            // Act
            var result = await _service
                .CreateAsync(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Draft", result.Status);
        }

        // ── CREATE — Duplicate ──
        [Fact]
        public async Task CreateAsync_DuplicatePeriod_ThrowsDuplicateEntryException()
        {
            // Arrange
            var dto = new MPSRequestDTO
            {
                ProductID = Guid.NewGuid(),
                PeriodStart = DateTime.UtcNow
                    .AddDays(1),
                PeriodEnd = DateTime.UtcNow
                    .AddDays(30),
                DemandPlanJSON = "{\"week1\": 100}"
            };

            _mockRepo.Setup(r =>
                r.GetByProductAndPeriodAsync(
                    dto.ProductID.Value,
                    dto.PeriodStart.Value,
                    dto.PeriodEnd.Value))
                .ReturnsAsync(new MPS());

            // Act & Assert
            await Assert.ThrowsAsync<
                DuplicateEntryException > (
                async () => await _service
                    .CreateAsync(dto));
        }

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task GetByIdAsync_NotFound_ReturnsNull()
        {
            // Arrange
            _mockRepo.Setup(r =>
                r.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync((MPS)null);

            // Act
            var result = await _service
                .GetByIdAsync(Guid.NewGuid());

            // Assert
            Assert.Null(result);
        }

        // ── DELETE ──
        [Fact]
        public async Task DeleteAsync_ValidId_ReturnsTrue()
        {
            // Arrange
            var mps = new MPS
            {
                MPSID = Guid.NewGuid()
            };

            _mockRepo.Setup(r =>
                r.GetByIdAsync(mps.MPSID))
                .ReturnsAsync(mps);

            _mockRepo.Setup(r =>
                r.DeleteAsync(mps.MPSID))
                .ReturnsAsync(true);

            // Act
            var result = await _service
                .DeleteAsync(mps.MPSID);

            // Assert
            Assert.True(result);
        }
    }
}