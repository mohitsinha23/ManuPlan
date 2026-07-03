using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ManuPlan.QualityManagement.Models.InterService;
using ManuPlan.QualityManagement.Services.Clients;

namespace ManuPlan.Quality.Tests.ClientServices;

public class MaintenanceClientServiceTests
{
    private static InterServiceMaintenanceWODto MakeDto() => new()
    {
        MaintID = null,
        WorkCenterID = Guid.Empty,
        ReportedAt = DateTimeOffset.UtcNow,
        DowntimeMinutes = 0,
        PerformedByFK = Guid.NewGuid(),
        Status = "Reported",
        Notes = "Auto-raised for Critical NC"
    };

    private static (MaintenanceClientService service, Mock<ILogger<MaintenanceClientService>> logger)
        Build(HttpStatusCode statusCode)
    {
        var handler = new FakeHttpMessageHandler(statusCode);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<MaintenanceClientService>>();
        return (new MaintenanceClientService(httpClient, logger.Object), logger);
    }

    private static (MaintenanceClientService service, Mock<ILogger<MaintenanceClientService>> logger)
        BuildThrowing()
    {
        var handler = new ThrowingHttpMessageHandler();
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<MaintenanceClientService>>();
        return (new MaintenanceClientService(httpClient, logger.Object), logger);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    public async Task CreateMaintenanceWOAsync_ShouldReturnTrue_WhenApiReturnsSuccess(HttpStatusCode code)
    {
        var (service, _) = Build(code);

        var result = await service.CreateMaintenanceWOAsync(MakeDto());

        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task CreateMaintenanceWOAsync_ShouldReturnFalse_WhenApiReturnsError(HttpStatusCode code)
    {
        var (service, _) = Build(code);

        var result = await service.CreateMaintenanceWOAsync(MakeDto());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateMaintenanceWOAsync_ShouldReturnFalse_WhenHttpRequestExceptionThrown()
    {
        var (service, _) = BuildThrowing();

        var result = await service.CreateMaintenanceWOAsync(MakeDto());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateMaintenanceWOAsync_ShouldNotThrow_WhenApiReturnsError()
    {
        var (service, _) = Build(HttpStatusCode.InternalServerError);

        var act = async () => await service.CreateMaintenanceWOAsync(MakeDto());

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateMaintenanceWOAsync_ShouldNotThrow_WhenNetworkFails()
    {
        var (service, _) = BuildThrowing();

        var act = async () => await service.CreateMaintenanceWOAsync(MakeDto());

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateMaintenanceWOAsync_ShouldPostToCorrectGatewayPath()
    {
        var handler = new CapturingHttpMessageHandler(HttpStatusCode.Created);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<MaintenanceClientService>>();
        var service = new MaintenanceClientService(httpClient, logger.Object);

        await service.CreateMaintenanceWOAsync(MakeDto());

        handler.LastRequest.Should().NotBeNull();
        handler.LastRequest!.RequestUri!.PathAndQuery.Should().Be("/gateway/maintenance/work-orders");
        handler.LastRequest.Method.Should().Be(HttpMethod.Post);
    }
}
