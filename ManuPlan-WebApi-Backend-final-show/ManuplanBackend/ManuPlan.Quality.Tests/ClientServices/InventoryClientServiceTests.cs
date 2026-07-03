using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ManuPlan.QualityManagement.Models.InterService;
using ManuPlan.QualityManagement.Services.Clients;

namespace ManuPlan.Quality.Tests.ClientServices;

public class InventoryClientServiceTests
{
    private static InterServiceMaterialMovementDto MakeDto() => new()
    {
        ProductID = Guid.NewGuid(),
        LotBatch = "SAMPLE-001",
        Quantity = 1,
        PerformedByFK = Guid.NewGuid(),
        PerformedAt = DateTimeOffset.UtcNow,
        Reason = "Adjustment",
        ReferenceID = Guid.NewGuid()
    };

    private static (InventoryClientService service, Mock<ILogger<InventoryClientService>> logger)
        Build(HttpStatusCode statusCode)
    {
        var handler = new FakeHttpMessageHandler(statusCode);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<InventoryClientService>>();
        return (new InventoryClientService(httpClient, logger.Object), logger);
    }

    private static (InventoryClientService service, Mock<ILogger<InventoryClientService>> logger)
        BuildThrowing()
    {
        var handler = new ThrowingHttpMessageHandler();
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<InventoryClientService>>();
        return (new InventoryClientService(httpClient, logger.Object), logger);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    public async Task CreateMaterialMovementAsync_ShouldReturnTrue_WhenApiReturnsSuccess(HttpStatusCode code)
    {
        var (service, _) = Build(code);

        var result = await service.CreateMaterialMovementAsync(MakeDto());

        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task CreateMaterialMovementAsync_ShouldReturnFalse_WhenApiReturnsError(HttpStatusCode code)
    {
        var (service, _) = Build(code);

        var result = await service.CreateMaterialMovementAsync(MakeDto());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateMaterialMovementAsync_ShouldReturnFalse_WhenHttpRequestExceptionThrown()
    {
        var (service, _) = BuildThrowing();

        var result = await service.CreateMaterialMovementAsync(MakeDto());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateMaterialMovementAsync_ShouldNotThrow_WhenApiReturnsError()
    {
        var (service, _) = Build(HttpStatusCode.InternalServerError);

        var act = async () => await service.CreateMaterialMovementAsync(MakeDto());

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateMaterialMovementAsync_ShouldNotThrow_WhenNetworkFails()
    {
        var (service, _) = BuildThrowing();

        var act = async () => await service.CreateMaterialMovementAsync(MakeDto());

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateMaterialMovementAsync_ShouldPostToCorrectGatewayPath()
    {
        var handler = new CapturingHttpMessageHandler(HttpStatusCode.Created);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<InventoryClientService>>();
        var service = new InventoryClientService(httpClient, logger.Object);

        await service.CreateMaterialMovementAsync(MakeDto());

        handler.LastRequest.Should().NotBeNull();
        handler.LastRequest!.RequestUri!.PathAndQuery.Should().Be("/gateway/inventory/movements");
        handler.LastRequest.Method.Should().Be(HttpMethod.Post);
    }
}
