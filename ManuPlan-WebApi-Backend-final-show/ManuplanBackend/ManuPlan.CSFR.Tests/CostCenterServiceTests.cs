using ManuPlan.CSFR.DTOs;
using ManuPlan.CSFR.Enums;
using ManuPlan.CSFR.Models;
using ManuPlan.CSFR.Repositories;
using ManuPlan.CSFR.Services;
using Moq;

namespace ManuPlan.CSFR.Tests
{
    public class CostCenterServiceTests
    {
        private readonly Mock<ICostCenterRepository> _mockRepo;
        private readonly CostCenterService _service;

        public CostCenterServiceTests()
        {
            _mockRepo = new Mock<ICostCenterRepository>();
            _service = new CostCenterService(_mockRepo.Object);
        }

        // ── GET ALL ──
        [Fact]
        public async Task GetAllAsync_ReturnsData()
        {
            var centers = new List<CostCenter>
            {
                new CostCenter
                {
                    CostCenterID = Guid.NewGuid(),
                    Name = "Assembly Line 1",
                    Type = CostCenterType.Production,
                    GLAccount = "5000-01",
                    Status = EntityStatus.Active
                }
            };

            _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<EntityStatus?>()))
                     .ReturnsAsync(centers);

            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.Single(result);
        }

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task GetByIdAsync_NotFound_ReturnsNull()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                     .ReturnsAsync((CostCenter?)null);

            var result = await _service.GetByIdAsync(Guid.NewGuid());

            Assert.Null(result);
        }

        // ── CREATE — Happy Path ──
        [Fact]
        public async Task CreateAsync_ValidDto_AddsAndReturnsEntity()
        {
            var dto = new CostCenterCreateDto
            {
                Name = "Assembly Line 1",
                Type = CostCenterType.Production,
                GLAccount = "5000-01",
                Status = EntityStatus.Active
            };

            _mockRepo.Setup(r => r.GetByGLAccountAsync(dto.GLAccount))
                     .ReturnsAsync((CostCenter?)null);
            _mockRepo.Setup(r => r.AddAsync(It.IsAny<CostCenter>()))
                     .Returns(Task.CompletedTask);

            var result = await _service.CreateAsync(dto);

            Assert.NotNull(result);
            Assert.Equal(dto.GLAccount, result.GLAccount);
            _mockRepo.Verify(r => r.AddAsync(It.IsAny<CostCenter>()), Times.Once);
        }

        // ── CREATE — Empty GLAccount ──
        [Fact]
        public async Task CreateAsync_EmptyGLAccount_ThrowsArgumentException()
        {
            var dto = new CostCenterCreateDto
            {
                Name = "X",
                Type = CostCenterType.Production,
                GLAccount = "   ",
                Status = EntityStatus.Active
            };

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
        }

        // ── CREATE — Duplicate GLAccount ──
        [Fact]
        public async Task CreateAsync_DuplicateGLAccount_ThrowsArgumentException()
        {
            var dto = new CostCenterCreateDto
            {
                Name = "X",
                Type = CostCenterType.Production,
                GLAccount = "5000-01",
                Status = EntityStatus.Active
            };

            _mockRepo.Setup(r => r.GetByGLAccountAsync(dto.GLAccount))
                     .ReturnsAsync(new CostCenter { CostCenterID = Guid.NewGuid(), GLAccount = dto.GLAccount });

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.CreateAsync(dto));
        }

        // ── UPDATE — Not Found ──
        [Fact]
        public async Task UpdateAsync_NotFound_ReturnsFalse()
        {
            _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                     .ReturnsAsync((CostCenter?)null);

            var dto = new CostCenterUpdateDto
            {
                Name = "Renamed",
                Type = CostCenterType.Production,
                GLAccount = "5000-01",
                Status = EntityStatus.Active
            };

            var result = await _service.UpdateAsync(Guid.NewGuid(), dto);

            Assert.False(result);
        }

        // ── UPDATE — Renames GL to one used by another center ──
        [Fact]
        public async Task UpdateAsync_GLAccountClash_ThrowsArgumentException()
        {
            var targetId = Guid.NewGuid();
            var existing = new CostCenter
            {
                CostCenterID = targetId,
                Name = "Existing",
                Type = CostCenterType.Production,
                GLAccount = "5000-OLD",
                Status = EntityStatus.Active
            };
            var dto = new CostCenterUpdateDto
            {
                Name = "Existing",
                Type = CostCenterType.Production,
                GLAccount = "5000-NEW",
                Status = EntityStatus.Active
            };

            _mockRepo.Setup(r => r.GetByIdAsync(targetId)).ReturnsAsync(existing);
            _mockRepo.Setup(r => r.GetByGLAccountAsync("5000-NEW"))
                     .ReturnsAsync(new CostCenter
                     {
                         CostCenterID = Guid.NewGuid(),
                         GLAccount = "5000-NEW"
                     });

            await Assert.ThrowsAsync<ArgumentException>(
                async () => await _service.UpdateAsync(targetId, dto));
        }
    }
}
