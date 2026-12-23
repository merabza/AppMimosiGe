using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Holidays.RegisterEasterDays;
using AppMimosiGe.WebApi.DependencyInjection;
using AppMimosiGe.WebApi.Endpoints.V1;
using AppMimosiGeShared.Contracts.V1.Responses;
using BackendCarcass.Application.Identity;
using BackendCarcass.Application.Rights;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Serilog;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;
using SystemTools.SystemToolsShared;
using Xunit;

namespace AppMimosiGe.Application.Tests.WebApi;

public sealed class HolidaysEndpointsTests
{
    private static readonly EasterDaysResponse Days = new(2026,
        [new EasterDayResponse(new DateTime(2026, 4, 12, 0, 0, 0, DateTimeKind.Unspecified), "აღდგომა", true)]);

    private static Mock<ICommandHandler<RegisterEasterDaysCommand, EasterDaysResponse>> Handler(
        Result<EasterDaysResponse> result)
    {
        var handler = new Mock<ICommandHandler<RegisterEasterDaysCommand, EasterDaysResponse>>();
        handler.Setup(h => h.Handle(It.IsAny<RegisterEasterDaysCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return handler;
    }

    private static RouteEndpoint EasterEndpoint(WebApplication app)
    {
        return EndpointsTestApp.MappedEndpoints(app)
            .Single(e => e.RoutePattern.RawText?.TrimStart('/') == "api/v1/holidays/easter");
    }

    [Fact]
    public async Task RegisterEasterDays_Success_ReturnsTheDays()
    {
        // Act
        Results<Ok<EasterDaysResponse>, ProblemHttpResult> result =
            await HolidaysEndpoints.RegisterEasterDays(Handler(Days).Object);

        // Assert
        Assert.Same(Days, Assert.IsType<Ok<EasterDaysResponse>>(result.Result).Value);
    }

    [Fact]
    public async Task RegisterEasterDays_Failure_ReturnsTheProblem()
    {
        // Act
        Results<Ok<EasterDaysResponse>, ProblemHttpResult> result = await HolidaysEndpoints.RegisterEasterDays(
            Handler(Result.Failure<EasterDaysResponse>(Error.Conflict("Any", "any"))).Object);

        // Assert
        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsType<ProblemHttpResult>(result.Result).StatusCode);
    }

    //აღდგომის დღეებს ის აფიქსირებს, ვისაც მენიუს „არასამუშაო დღეები“ აქვს
    [Theory]
    [InlineData(false, StatusCodes.Status403Forbidden, 0)]
    [InlineData(true, StatusCodes.Status200OK, 1)]
    public async Task Easter_RunsOnlyWithTheHolidaysMenuRight(bool hasRight, int statusCode, int handledTimes)
    {
        // Arrange
        Mock<ICommandHandler<RegisterEasterDaysCommand, EasterDaysResponse>> handler = Handler(Days);
        var rights = new Mock<IUserRightsRepository>();
        rights.Setup(r => r.GetDataTypeIdByKey(It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync(5);
        rights.Setup(r => r.CheckMenuRight(5, "Admin", 5, 5, "Holidays", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasRight);
        var databaseAbstraction = new Mock<IDatabaseAbstraction>();
        databaseAbstraction.Setup(d => d.GetTableName<It.IsAnyType>()).Returns("AnyTable");
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.Roles).Returns(["Admin"]);
        await using WebApplication app = EndpointsTestApp.Build(services =>
        {
            services.AddSingleton(rights.Object);
            services.AddSingleton(databaseAbstraction.Object);
            services.AddSingleton(currentUser.Object);
            services.AddSingleton(handler.Object);
        });
        app.UseHolidaysEndpoints(null);
        var httpContext = new DefaultHttpContext { RequestServices = app.Services };
        httpContext.Request.Method = HttpMethods.Post;

        // Act
        await EasterEndpoint(app).RequestDelegate!(httpContext);

        // Assert
        Assert.Equal(statusCode, httpContext.Response.StatusCode);
        handler.Verify(h => h.Handle(It.IsAny<RegisterEasterDaysCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(handledTimes));
    }

    [Fact]
    public async Task UseAppMimosiGeApi_MapsTheEasterEndpointAsPostWithAuthorization()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();
        var logger = new Mock<ILogger>();

        // Act
        Assert.True(app.UseAppMimosiGeApi(logger.Object));

        // Assert
        RouteEndpoint endpoint = EasterEndpoint(app);
        Assert.Equal(["POST"], endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods);
        Assert.NotEmpty(endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>());
        logger.Verify(l => l.Information("{MethodName} Started", nameof(HolidaysEndpoints.UseHolidaysEndpoints)),
            Times.Once);
        logger.Verify(l => l.Information("{MethodName} Finished", nameof(HolidaysEndpoints.UseHolidaysEndpoints)),
            Times.Once);
    }
}
