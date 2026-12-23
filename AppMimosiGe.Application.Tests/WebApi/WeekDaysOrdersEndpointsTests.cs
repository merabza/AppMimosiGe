using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.WeekDaysOrders.CreateWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.DeleteWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrderPrint;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrders;
using AppMimosiGe.Application.WeekDaysOrders.UpdateWeekDaysOrder;
using AppMimosiGe.WebApi.DependencyInjection;
using AppMimosiGe.WebApi.Endpoints.V1;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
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

public sealed class WeekDaysOrdersEndpointsTests
{
    private static readonly DateTime First = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static readonly WeekDaysOrderRequest Request = new() { EffectiveDate = First, Days = [] };

    private static readonly WeekDaysOrderPrintResponse Print = new(5, "26.5", First, First, "ორგანიზაცია", "დირექტორი",
        "ხელმომწერი", []);

    private static Mock<IQueryHandler<TQuery, TResponse>> QueryHandler<TQuery, TResponse>(Result<TResponse> result)
        where TQuery : IQuery<TResponse>
    {
        var handler = new Mock<IQueryHandler<TQuery, TResponse>>();
        handler.Setup(h => h.Handle(It.IsAny<TQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);
        return handler;
    }

    private static Mock<ICommandHandler<TCommand>> CommandHandler<TCommand>(Result result) where TCommand : ICommand
    {
        var handler = new Mock<ICommandHandler<TCommand>>();
        handler.Setup(h => h.Handle(It.IsAny<TCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);
        return handler;
    }

    private static Mock<ICommandHandler<TCommand, TResponse>> CommandHandler<TCommand, TResponse>(
        Result<TResponse> result) where TCommand : ICommand<TResponse>
    {
        var handler = new Mock<ICommandHandler<TCommand, TResponse>>();
        handler.Setup(h => h.Handle(It.IsAny<TCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(result);
        return handler;
    }

    private static void AssertProblem(IResult result, int statusCode)
    {
        Assert.Equal(statusCode, Assert.IsType<ProblemHttpResult>(result).StatusCode);
    }

    [Fact]
    public async Task GetList_Success_ReturnsOk()
    {
        // Arrange
        List<WeekDaysOrderResponse> rows = [];

        // Act
        Results<Ok<List<WeekDaysOrderResponse>>, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.GetList(
            QueryHandler<GetWeekDaysOrdersQuery, List<WeekDaysOrderResponse>>(rows).Object);

        // Assert
        Assert.Same(rows, Assert.IsType<Ok<List<WeekDaysOrderResponse>>>(result.Result).Value);
    }

    [Fact]
    public async Task GetOne_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        var order = new WeekDaysOrderResponse(5, "26.5", First, First, [], false);
        Mock<IQueryHandler<GetWeekDaysOrderQuery, WeekDaysOrderResponse>> handler =
            QueryHandler<GetWeekDaysOrderQuery, WeekDaysOrderResponse>(order);

        // Act
        Results<Ok<WeekDaysOrderResponse>, ProblemHttpResult> result =
            await WeekDaysOrdersEndpoints.GetOne(5, handler.Object);

        // Assert
        Assert.Same(order, Assert.IsType<Ok<WeekDaysOrderResponse>>(result.Result).Value);
        handler.Verify(h => h.Handle(new GetWeekDaysOrderQuery(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task GetOne_NotFound_Returns404()
    {
        // Act
        Results<Ok<WeekDaysOrderResponse>, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.GetOne(5,
            QueryHandler<GetWeekDaysOrderQuery, WeekDaysOrderResponse>(WeekDaysOrderErrors.WeekDaysOrderNotFound).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task GetPrint_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        Mock<IQueryHandler<GetWeekDaysOrderPrintQuery, WeekDaysOrderPrintResponse>> handler =
            QueryHandler<GetWeekDaysOrderPrintQuery, WeekDaysOrderPrintResponse>(Print);

        // Act
        Results<Ok<WeekDaysOrderPrintResponse>, ProblemHttpResult> result =
            await WeekDaysOrdersEndpoints.GetPrint(5, handler.Object);

        // Assert
        Assert.Same(Print, Assert.IsType<Ok<WeekDaysOrderPrintResponse>>(result.Result).Value);
        handler.Verify(h => h.Handle(new GetWeekDaysOrderPrintQuery(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task GetPrint_NotFound_Returns404()
    {
        // Act
        Results<Ok<WeekDaysOrderPrintResponse>, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.GetPrint(5,
            QueryHandler<GetWeekDaysOrderPrintQuery, WeekDaysOrderPrintResponse>(WeekDaysOrderErrors.WeekDaysOrderNotFound)
                .Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Create_Success_ReturnsTheIdAndPassesTheRequest()
    {
        // Arrange
        Mock<ICommandHandler<CreateWeekDaysOrderCommand, int>> handler =
            CommandHandler<CreateWeekDaysOrderCommand, int>(5);

        // Act
        Results<Ok<int>, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.Create(Request, handler.Object);

        // Assert
        Assert.Equal(5, Assert.IsType<Ok<int>>(result.Result).Value);
        handler.Verify(h => h.Handle(new CreateWeekDaysOrderCommand(Request), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Create_InvalidRequest_Returns400()
    {
        // Act
        Results<Ok<int>, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.Create(Request,
            CommandHandler<CreateWeekDaysOrderCommand, int>(WeekDaysOrderErrors.NoWorkingWeekDay).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Update_Success_ReturnsOkAndPassesTheIdAndRequest()
    {
        // Arrange
        Mock<ICommandHandler<UpdateWeekDaysOrderCommand>> handler =
            CommandHandler<UpdateWeekDaysOrderCommand>(Result.Success());

        // Act
        Results<Ok, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.Update(5, Request, handler.Object);

        // Assert
        Assert.IsType<Ok>(result.Result);
        handler.Verify(h => h.Handle(new UpdateWeekDaysOrderCommand(5, Request), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Update_LockedOrder_Returns409()
    {
        // Act
        Results<Ok, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.Update(5, Request,
            CommandHandler<UpdateWeekDaysOrderCommand>(Result.Failure(WeekDaysOrderErrors.SalaryIsPaid(First, First)))
                .Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Delete_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        Mock<ICommandHandler<DeleteWeekDaysOrderCommand>> handler =
            CommandHandler<DeleteWeekDaysOrderCommand>(Result.Success());

        // Act
        Results<Ok, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.Delete(5, handler.Object);

        // Assert
        Assert.IsType<Ok>(result.Result);
        handler.Verify(h => h.Handle(new DeleteWeekDaysOrderCommand(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Delete_NotFound_Returns404()
    {
        // Act
        Results<Ok, ProblemHttpResult> result = await WeekDaysOrdersEndpoints.Delete(5,
            CommandHandler<DeleteWeekDaysOrderCommand>(Result.Failure(WeekDaysOrderErrors.WeekDaysOrderNotFound)).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    //რუკაზე მიბმული endpoint ჯერ ჯგუფის ფილტრს უშვებს (მენიუ „კვირის დღეების ბრძანებები“): უფლების გარეშე 403-ია და
    //handler-ი არ ეშვება. ფილტრი ჯგუფზეა, ამიტომ query-საც და command-საც იცავს
    [Theory]
    [InlineData(false, StatusCodes.Status403Forbidden, 0)]
    [InlineData(true, StatusCodes.Status200OK, 1)]
    public async Task GetPrint_RunsOnlyWithTheWeekDaysOrdersMenuRight(bool hasRight, int statusCode, int handledTimes)
    {
        // Arrange
        Mock<IQueryHandler<GetWeekDaysOrderPrintQuery, WeekDaysOrderPrintResponse>> handler =
            QueryHandler<GetWeekDaysOrderPrintQuery, WeekDaysOrderPrintResponse>(Print);
        await using WebApplication app = AppWithRights(hasRight, services => services.AddSingleton(handler.Object));
        DefaultHttpContext httpContext = HttpRequest(app, HttpMethods.Get);

        // Act
        await Endpoint(app, "api/v1/weekdaysorders/{orderId:int}/print", HttpMethods.Get)(httpContext);

        // Assert
        Assert.Equal(statusCode, httpContext.Response.StatusCode);
        handler.Verify(h => h.Handle(new GetWeekDaysOrderPrintQuery(5), It.IsAny<CancellationToken>()),
            Times.Exactly(handledTimes));
    }

    [Theory]
    [InlineData(false, StatusCodes.Status403Forbidden, 0)]
    [InlineData(true, StatusCodes.Status200OK, 1)]
    public async Task Delete_RunsOnlyWithTheWeekDaysOrdersMenuRight(bool hasRight, int statusCode, int handledTimes)
    {
        // Arrange
        Mock<ICommandHandler<DeleteWeekDaysOrderCommand>> handler =
            CommandHandler<DeleteWeekDaysOrderCommand>(Result.Success());
        await using WebApplication app = AppWithRights(hasRight, services => services.AddSingleton(handler.Object));
        DefaultHttpContext httpContext = HttpRequest(app, HttpMethods.Delete);

        // Act
        await Endpoint(app, "api/v1/weekdaysorders/{orderId:int}", HttpMethods.Delete)(httpContext);

        // Assert
        Assert.Equal(statusCode, httpContext.Response.StatusCode);
        handler.Verify(h => h.Handle(new DeleteWeekDaysOrderCommand(5), It.IsAny<CancellationToken>()),
            Times.Exactly(handledTimes));
    }

    //SPA-ს მიერ გამოძახებული route-ები თავისი HTTP მეთოდებით
    [Theory]
    [InlineData("api/v1/weekdaysorders/", "GET")]
    [InlineData("api/v1/weekdaysorders/{orderId:int}", "GET")]
    [InlineData("api/v1/weekdaysorders/{orderId:int}/print", "GET")]
    [InlineData("api/v1/weekdaysorders/", "POST")]
    [InlineData("api/v1/weekdaysorders/{orderId:int}", "PUT")]
    [InlineData("api/v1/weekdaysorders/{orderId:int}", "DELETE")]
    public async Task UseAppMimosiGeApi_MapsWeekDaysOrdersEndpoints(string pattern, string method)
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();

        // Act
        Assert.True(app.UseAppMimosiGeApi(null));

        // Assert
        List<RouteEndpoint> endpoints = EndpointsTestApp.MappedEndpoints(app);
        Assert.Contains(endpoints,
            e => e.RoutePattern.RawText?.TrimStart('/') == pattern &&
                 e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(method));
    }

    [Fact]
    public async Task UseWeekDaysOrdersEndpoints_MapsSixEndpointsThatRequireAuthorization()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();

        // Act
        Assert.True(app.UseWeekDaysOrdersEndpoints(null));

        // Assert
        List<RouteEndpoint> endpoints = EndpointsTestApp.MappedEndpoints(app);
        Assert.Equal(6, endpoints.Count);
        Assert.All(endpoints, e => Assert.NotEmpty(e.Metadata.GetOrderedMetadata<IAuthorizeData>()));
    }

    [Fact]
    public async Task UseWeekDaysOrdersEndpoints_WithDebugLogger_LogsStartAndFinish()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();
        var logger = new Mock<ILogger>();

        // Act
        app.UseWeekDaysOrdersEndpoints(logger.Object);

        // Assert
        logger.Verify(
            l => l.Information("{MethodName} Started", nameof(WeekDaysOrdersEndpoints.UseWeekDaysOrdersEndpoints)),
            Times.Once);
        logger.Verify(
            l => l.Information("{MethodName} Finished", nameof(WeekDaysOrdersEndpoints.UseWeekDaysOrdersEndpoints)),
            Times.Once);
    }

    //UseAppMimosiGeApi თავის debug logger-ს კვირის დღეების ბრძანებების endpoint-ებსაც გადასცემს
    [Fact]
    public async Task UseAppMimosiGeApi_WithDebugLogger_LogsTheWeekDaysOrdersStep()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();
        var logger = new Mock<ILogger>();

        // Act
        app.UseAppMimosiGeApi(logger.Object);

        // Assert
        logger.Verify(
            l => l.Information("{MethodName} Started", nameof(WeekDaysOrdersEndpoints.UseWeekDaysOrdersEndpoints)),
            Times.Once);
    }

    //აპი კვირის დღეების ბრძანებების endpoint-ებით; ბუღალტრის მენიუს უფლება hasRight-ია
    private static WebApplication AppWithRights(bool hasRight, Action<IServiceCollection> addHandler)
    {
        var rights = new Mock<IUserRightsRepository>();
        rights.Setup(r => r.GetDataTypeIdByKey(It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync(5);
        rights.Setup(r => r.CheckMenuRight(5, "Accountant", 5, 5, "weekDaysOrders", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasRight);
        var databaseAbstraction = new Mock<IDatabaseAbstraction>();
        databaseAbstraction.Setup(d => d.GetTableName<It.IsAnyType>()).Returns("AnyTable");
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.Roles).Returns(["Accountant"]);
        WebApplication app = EndpointsTestApp.Build(services =>
        {
            services.AddSingleton(rights.Object);
            services.AddSingleton(databaseAbstraction.Object);
            services.AddSingleton(currentUser.Object);
            addHandler(services);
        });
        app.UseWeekDaysOrdersEndpoints(null);
        return app;
    }

    private static DefaultHttpContext HttpRequest(WebApplication app, string method)
    {
        var httpContext = new DefaultHttpContext { RequestServices = app.Services };
        httpContext.Request.Method = method;
        httpContext.Request.RouteValues["orderId"] = "5";
        return httpContext;
    }

    private static RequestDelegate Endpoint(WebApplication app, string pattern, string method)
    {
        return EndpointsTestApp.MappedEndpoints(app).Single(e =>
            e.RoutePattern.RawText?.TrimStart('/') == pattern &&
            e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Contains(method)).RequestDelegate!;
    }
}
