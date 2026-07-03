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
    public class MRPRunServiceTests
    {
        private readonly Mock<IMRPRunRepository>
            _mockRunRepo;
        private readonly Mock<IPlannedOrderRepository>
            _mockOrderRepo;
        private readonly Mock<IMPSRepository>
            _mockMPSRepo;
        private readonly Mock<IGatewayHttpService>
            _mockGateway;
        private readonly Mock<IHttpContextAccessor>
            _mockAccessor;
        private readonly Mock<IConfiguration>
            _mockConfig;
        private readonly Mock<ILogger<MRPRunService>>
            _mockLogger;
        private readonly MRPRunService _service;

        public MRPRunServiceTests()
        {
            _mockRunRepo =
                new Mock<IMRPRunRepository>();
            _mockOrderRepo =
                new Mock<IPlannedOrderRepository>();
            _mockMPSRepo =
                new Mock<IMPSRepository>();
            _mockGateway =
                new Mock<IGatewayHttpService>();
            _mockAccessor =
                new Mock<IHttpContextAccessor>();
            _mockConfig =
                new Mock<IConfiguration>();
            _mockLogger =
                new Mock<ILogger<MRPRunService>>();

            _service = new MRPRunService(
                _mockRunRepo.Object,
                _mockOrderRepo.Object,
                _mockMPSRepo.Object,
                _mockGateway.Object,
                _mockAccessor.Object,
                _mockConfig.Object,
                _mockLogger.Object);
        }

        // ── GET ALL ──
        [Fact]
        public async Task
            GetAllAsync_ReturnsData()
        {
            // Arrange
            var runs = new List<MRPRun>
            {
                new MRPRun
                {
                    RunID = Guid.NewGuid(),
                    Status =
                        MRPRunStatus.Completed,
                    ParametersJSON = "{}",
                    ResultsSummaryJSON = "{}"
                }
            };

            _mockRunRepo.Setup(r =>
                r.GetAllAsync())
                .ReturnsAsync(runs);

            // Act
            var result = await _service
                .GetAllAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
        }

        // ── GET BY ID — Not Found ──
        [Fact]
        public async Task
            GetByIdAsync_NotFound_ReturnsNull()
        {
            // Arrange
            _mockRunRepo.Setup(r =>
                r.GetByIdAsync(
                    It.IsAny<Guid>()))
                .ReturnsAsync((MRPRun)null);

            // Act
            var result = await _service
                .GetByIdAsync(Guid.NewGuid());

            // Assert
            Assert.Null(result);
        }

        // ── RUN MRP — Invalid JSON ──
        [Fact]
        public async Task
            RunMRPAsync_InvalidJson_ThrowsBusinessRuleException()
        {
            // Arrange
            var httpContext =
                new DefaultHttpContext();
            httpContext.Request
                .Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(
                a => a.HttpContext)
                .Returns(httpContext);

            var dto = new MRPRunRequestDTO
            {
                ParametersJSON = "invalid json"
            };

            // Act & Assert
            await Assert.ThrowsAsync
                <BusinessRuleException > (
                async () => await _service
                    .RunMRPAsync(dto));
        }

        // ── RUN MRP — Past Date ──
        [Fact]
        public async Task
            RunMRPAsync_PastDate_ThrowsBusinessRuleException()
        {
            // Arrange
            var httpContext =
                new DefaultHttpContext();
            httpContext.Request
                .Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(
                a => a.HttpContext)
                .Returns(httpContext);

            var dto = new MRPRunRequestDTO
            {
                // ← finalProductQty hataya!
                // productID + requiredDate only!
                ParametersJSON =
                    "{\"productID\": " +
                    "\"a1b2c3d4-0001-0001-0001" +
                    "-000000000001\", " +
                    "\"requiredDate\": " +
                    "\"2020-01-01T00:00:00\"}"
            };

            // Act & Assert
            await Assert.ThrowsAsync
                <BusinessRuleException > (
                async () => await _service
                    .RunMRPAsync(dto));
        }

        // ── RUN MRP — No MPS Found ──
        [Fact]
        public async Task
            RunMRPAsync_NoMPS_ThrowsBusinessRuleException()
        {
            // Arrange
            var httpContext =
                new DefaultHttpContext();
            httpContext.Request
                .Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(
                a => a.HttpContext)
                .Returns(httpContext);

            // No MPS found!
            _mockMPSRepo.Setup(r =>
                r.GetLatestByProductIdAsync(
                    It.IsAny<Guid>()))
                .ReturnsAsync((MPS)null);

            var dto = new MRPRunRequestDTO
            {
                ParametersJSON =
                    "{\"productID\": " +
                    "\"a1b2c3d4-0001-0001-0001" +
                    "-000000000001\", " +
                    "\"requiredDate\": " +
                    "\"2026-12-01T00:00:00\"}"
            };

            // Act & Assert
            await Assert.ThrowsAsync
                <BusinessRuleException > (
                async () => await _service
                    .RunMRPAsync(dto));
        }

        // ── RUN MRP — Invalid DemandPlanJSON ──
        [Fact]
        public async Task
            RunMRPAsync_InvalidDemandPlanJSON_ThrowsBusinessRuleException()
        {
            // Arrange
            var httpContext =
                new DefaultHttpContext();
            httpContext.Request
                .Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(
                a => a.HttpContext)
                .Returns(httpContext);

            // MPS with invalid DemandPlanJSON!
            var mps = new MPS
            {
                MPSID = Guid.NewGuid(),
                ProductID = Guid.NewGuid(),
                DemandPlanJSON =
                    "invalid json"
                // ← Invalid! ❌
            };

            _mockMPSRepo.Setup(r =>
                r.GetLatestByProductIdAsync(
                    It.IsAny<Guid>()))
                .ReturnsAsync(mps);

            var dto = new MRPRunRequestDTO
            {
                ParametersJSON =
                    "{\"productID\": " +
                    "\"a1b2c3d4-0001-0001-0001" +
                    "-000000000001\", " +
                    "\"requiredDate\": " +
                    "\"2026-12-01T00:00:00\"}"
            };

            // Act & Assert
            await Assert.ThrowsAsync
                <BusinessRuleException > (
                async () => await _service
                    .RunMRPAsync(dto));
        }

        // ── RUN MRP — Zero Demand ──
        [Fact]
        public async Task
            RunMRPAsync_ZeroDemand_ThrowsBusinessRuleException()
        {
            // Arrange
            var httpContext =
                new DefaultHttpContext();
            httpContext.Request
                .Headers["Authorization"]
                = "Bearer test-token";

            _mockAccessor.Setup(
                a => a.HttpContext)
                .Returns(httpContext);

            // MPS with zero demand!
            var mps = new MPS
            {
                MPSID = Guid.NewGuid(),
                ProductID = Guid.NewGuid(),
                DemandPlanJSON =
                    "{\"week1\": 0, " +
                    "\"week2\": 0, " +
                    "\"week3\": 0, " +
                    "\"week4\": 0}"
                // ← All zeros! ❌
            };

            _mockMPSRepo.Setup(r =>
                r.GetLatestByProductIdAsync(
                    It.IsAny<Guid>()))
                .ReturnsAsync(mps);

            var dto = new MRPRunRequestDTO
            {
                ParametersJSON =
                    "{\"productID\": " +
                    "\"a1b2c3d4-0001-0001-0001" +
                    "-000000000001\", " +
                    "\"requiredDate\": " +
                    "\"2026-12-01T00:00:00\"}"
            };

            // Act & Assert
            await Assert.ThrowsAsync
                <BusinessRuleException > (
                async () => await _service
                    .RunMRPAsync(dto));
        }
    }
}