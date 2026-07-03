using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using ManuPlan.Inventory.Models.InterService;
using ManuPlan.Inventory.Services.Clients;

namespace ManuPlan.Inventory.Tests.ClientServices;

public class QualityClientServiceTests
{
    private static readonly Guid DetectedBy = Guid.NewGuid();

    private static InterServiceNonConformanceDto MakeDto() => new()
    {
        RelatedWOID = Guid.Empty,
        DetectedAt = DateTime.UtcNow,
        DetectedByFK = DetectedBy,
        Description = "Cycle count discrepancy on lot LOT-001 at location 1: counted 100, discrepancy 15",
        Severity = "Minor",
        CAPAJSON = "{}",
        Status = "Open"
    };

    private static (QualityClientService service, Mock<ILogger<QualityClientService>> logger)
        Build(HttpStatusCode statusCode, string responseBody = "")
    {
        var handler = new FakeHttpMessageHandler(statusCode, responseBody);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<QualityClientService>>();
        return (new QualityClientService(httpClient, logger.Object), logger);
    }

    private static (QualityClientService service, Mock<ILogger<QualityClientService>> logger)
        BuildThrowing()
    {
        var handler = new ThrowingHttpMessageHandler();
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<QualityClientService>>();
        return (new QualityClientService(httpClient, logger.Object), logger);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Created)]
    public async Task CreateNonConformanceAsync_ShouldReturnTrue_WhenApiReturnsSuccess(HttpStatusCode code)
    {
        var (service, _) = Build(code);

        var result = await service.CreateNonConformanceAsync(MakeDto());

        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task CreateNonConformanceAsync_ShouldReturnFalse_WhenApiReturnsError(HttpStatusCode code)
    {
        var (service, _) = Build(code);

        var result = await service.CreateNonConformanceAsync(MakeDto());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateNonConformanceAsync_ShouldReturnFalse_WhenHttpRequestExceptionThrown()
    {
        var (service, _) = BuildThrowing();

        var result = await service.CreateNonConformanceAsync(MakeDto());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateNonConformanceAsync_ShouldNotThrow_WhenApiReturnsError()
    {
        var (service, _) = Build(HttpStatusCode.InternalServerError);

        var act = async () => await service.CreateNonConformanceAsync(MakeDto());

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateNonConformanceAsync_ShouldNotThrow_WhenNetworkFails()
    {
        var (service, _) = BuildThrowing();

        var act = async () => await service.CreateNonConformanceAsync(MakeDto());

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CreateNonConformanceAsync_ShouldPostToCorrectGatewayPath()
    {
        var handler = new CapturingHttpMessageHandler(HttpStatusCode.Created);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5000") };
        var logger = new Mock<ILogger<QualityClientService>>();
        var service = new QualityClientService(httpClient, logger.Object);

        await service.CreateNonConformanceAsync(MakeDto());

        handler.LastRequest.Should().NotBeNull();
        handler.LastRequest!.RequestUri!.PathAndQuery.Should().Be("/gateway/quality/NonConformance");
        handler.LastRequest.Method.Should().Be(HttpMethod.Post);
    }
}
