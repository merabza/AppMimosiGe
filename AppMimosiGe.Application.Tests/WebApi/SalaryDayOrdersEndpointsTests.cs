using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.CreateSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.DeleteSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrderPrint;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrders;
using AppMimosiGe.Application.SalaryDayOrders.UpdateSalaryDayOrder;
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

public sealed class SalaryDayOrdersEndpointsTests
{
    private static readonly DateTime First = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static readonly SalaryDayOrderRequest Request = new() { OrderDate = First, SalaryDay = 5, MonthKind = 1 };

    private static readonly SalaryDayOrderPrintResponse Print = new(5, "26.5", First, First, "ორგანიზაცია", "დირექტორი",
        "ხელმომწერი", 5, 1, [6, 7], []);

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
        List<SalaryDayOrderResponse> rows = [];

        // Act
        Results<Ok<List<SalaryDayOrderResponse>>, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.GetList(
            QueryHandler<GetSalaryDayOrdersQuery, List<SalaryDayOrderResponse>>(rows).Object);

        // Assert
        Assert.Same(rows, Assert.IsType<Ok<List<SalaryDayOrderResponse>>>(result.Result).Value);
    }

    [Fact]
    public async Task GetOne_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        var order = new SalaryDayOrderResponse(5, "26.5", First, First, 5, 1, [6, 7], [], false);
        Mock<IQueryHandler<GetSalaryDayOrderQuery, SalaryDayOrderResponse>> handler =
            QueryHandler<GetSalaryDayOrderQuery, SalaryDayOrderResponse>(order);

        // Act
        Results<Ok<SalaryDayOrderResponse>, ProblemHttpResult> result =
            await SalaryDayOrdersEndpoints.GetOne(5, handler.Object);

        // Assert
        Assert.Same(order, Assert.IsType<Ok<SalaryDayOrderResponse>>(result.Result).Value);
        handler.Verify(h => h.Handle(new GetSalaryDayOrderQuery(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task GetOne_NotFound_Returns404()
    {
        // Act
        Results<Ok<SalaryDayOrderResponse>, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.GetOne(5,
            QueryHandler<GetSalaryDayOrderQuery, SalaryDayOrderResponse>(SalaryDayOrderErrors.SalaryDayOrderNotFound).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task GetPrint_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        Mock<IQueryHandler<GetSalaryDayOrderPrintQuery, SalaryDayOrderPrintResponse>> handler =
            QueryHandler<GetSalaryDayOrderPrintQuery, SalaryDayOrderPrintResponse>(Print);

        // Act
        Results<Ok<SalaryDayOrderPrintResponse>, ProblemHttpResult> result =
            await SalaryDayOrdersEndpoints.GetPrint(5, handler.Object);

        // Assert
        Assert.Same(Print, Assert.IsType<Ok<SalaryDayOrderPrintResponse>>(result.Result).Value);
        handler.Verify(h => h.Handle(new GetSalaryDayOrderPrintQuery(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task GetPrint_NotFound_Returns404()
    {
        // Act
        Results<Ok<SalaryDayOrderPrintResponse>, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.GetPrint(5,
            QueryHandler<GetSalaryDayOrderPrintQuery, SalaryDayOrderPrintResponse>(SalaryDayOrderErrors.SalaryDayOrderNotFound)
                .Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Create_Success_ReturnsTheIdAndPassesTheRequest()
    {
        // Arrange
        Mock<ICommandHandler<CreateSalaryDayOrderCommand, int>> handler =
            CommandHandler<CreateSalaryDayOrderCommand, int>(5);

        // Act
        Results<Ok<int>, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.Create(Request, handler.Object);

        // Assert
        Assert.Equal(5, Assert.IsType<Ok<int>>(result.Result).Value);
        handler.Verify(h => h.Handle(new CreateSalaryDayOrderCommand(Request), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Create_InvalidRequest_Returns400()
    {
        // Act
        Results<Ok<int>, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.Create(Request,
            CommandHandler<CreateSalaryDayOrderCommand, int>(SalaryDayOrderErrors.CurrentMonthIsNotSupported).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Update_Success_ReturnsOkAndPassesTheIdAndRequest()
    {
        // Arrange
        Mock<ICommandHandler<UpdateSalaryDayOrderCommand>> handler =
            CommandHandler<UpdateSalaryDayOrderCommand>(Result.Success());

        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.Update(5, Request, handler.Object);

        // Assert
        Assert.IsType<Ok>(result.Result);
        handler.Verify(h => h.Handle(new UpdateSalaryDayOrderCommand(5, Request), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Update_LockedOrder_Returns409()
    {
        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.Update(5, Request,
            CommandHandler<UpdateSalaryDayOrderCommand>(Result.Failure(SalaryDayOrderErrors.SalaryDayOrderIsLocked(First, First)))
                .Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Delete_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        Mock<ICommandHandler<DeleteSalaryDayOrderCommand>> handler =
            CommandHandler<DeleteSalaryDayOrderCommand>(Result.Success());

        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.Delete(5, handler.Object);

        // Assert
        Assert.IsType<Ok>(result.Result);
        handler.Verify(h => h.Handle(new DeleteSalaryDayOrderCommand(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Delete_NotFound_Returns404()
    {
        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryDayOrdersEndpoints.Delete(5,
            CommandHandler<DeleteSalaryDayOrderCommand>(Result.Failure(SalaryDayOrderErrors.SalaryDayOrderNotFound)).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    //რუკაზე მიბმული endpoint ჯერ ჯგუფის ფილტრს უშვებს (მენიუ „ხელფასის ბრძანებები“, D228): უფლების გარეშე 403-ია და
    //handler-ი არ ეშვება. ფილტრი ჯგუფზეა, ამიტომ query-საც და command-საც იცავს
    [Theory]
    [InlineData(false, StatusCodes.Status403Forbidden, 0)]
    [InlineData(true, StatusCodes.Status200OK, 1)]
    public async Task GetPrint_RunsOnlyWithTheSalaryDayOrdersMenuRight(bool hasRight, int statusCode, int handledTimes)
    {
        // Arrange
        Mock<IQueryHandler<GetSalaryDayOrderPrintQuery, SalaryDayOrderPrintResponse>> handler =
            QueryHandler<GetSalaryDayOrderPrintQuery, SalaryDayOrderPrintResponse>(Print);
        await using WebApplication app = AppWithRights(hasRight, services => services.AddSingleton(handler.Object));
        DefaultHttpContext httpContext = HttpRequest(app, HttpMethods.Get);

        // Act
        await Endpoint(app, "api/v1/salarydayorders/{orderId:int}/print", HttpMethods.Get)(httpContext);

        // Assert
        Assert.Equal(statusCode, httpContext.Response.StatusCode);
        handler.Verify(h => h.Handle(new GetSalaryDayOrderPrintQuery(5), It.IsAny<CancellationToken>()),
            Times.Exactly(handledTimes));
    }

    [Theory]
    [InlineData(false, StatusCodes.Status403Forbidden, 0)]
    [InlineData(true, StatusCodes.Status200OK, 1)]
    public async Task Delete_RunsOnlyWithTheSalaryDayOrdersMenuRight(bool hasRight, int statusCode, int handledTimes)
    {
        // Arrange
        Mock<ICommandHandler<DeleteSalaryDayOrderCommand>> handler =
            CommandHandler<DeleteSalaryDayOrderCommand>(Result.Success());
        await using WebApplication app = AppWithRights(hasRight, services => services.AddSingleton(handler.Object));
        DefaultHttpContext httpContext = HttpRequest(app, HttpMethods.Delete);

        // Act
        await Endpoint(app, "api/v1/salarydayorders/{orderId:int}", HttpMethods.Delete)(httpContext);

        // Assert
        Assert.Equal(statusCode, httpContext.Response.StatusCode);
        handler.Verify(h => h.Handle(new DeleteSalaryDayOrderCommand(5), It.IsAny<CancellationToken>()),
            Times.Exactly(handledTimes));
    }

    //SPA-ს მიერ გამოძახებული route-ები თავისი HTTP მეთოდებით
    [Theory]
    [InlineData("api/v1/salarydayorders/", "GET")]
    [InlineData("api/v1/salarydayorders/{orderId:int}", "GET")]
    [InlineData("api/v1/salarydayorders/{orderId:int}/print", "GET")]
    [InlineData("api/v1/salarydayorders/", "POST")]
    [InlineData("api/v1/salarydayorders/{orderId:int}", "PUT")]
    [InlineData("api/v1/salarydayorders/{orderId:int}", "DELETE")]
    public async Task UseAppMimosiGeApi_MapsSalaryDayOrdersEndpoints(string pattern, string method)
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
    public async Task UseSalaryDayOrdersEndpoints_MapsSixEndpointsThatRequireAuthorization()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();

        // Act
        Assert.True(app.UseSalaryDayOrdersEndpoints(null));

        // Assert
        List<RouteEndpoint> endpoints = EndpointsTestApp.MappedEndpoints(app);
        Assert.Equal(6, endpoints.Count);
        Assert.All(endpoints, e => Assert.NotEmpty(e.Metadata.GetOrderedMetadata<IAuthorizeData>()));
    }

    [Fact]
    public async Task UseSalaryDayOrdersEndpoints_WithDebugLogger_LogsStartAndFinish()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();
        var logger = new Mock<ILogger>();

        // Act
        app.UseSalaryDayOrdersEndpoints(logger.Object);

        // Assert
        logger.Verify(
            l => l.Information("{MethodName} Started", nameof(SalaryDayOrdersEndpoints.UseSalaryDayOrdersEndpoints)),
            Times.Once);
        logger.Verify(
            l => l.Information("{MethodName} Finished", nameof(SalaryDayOrdersEndpoints.UseSalaryDayOrdersEndpoints)),
            Times.Once);
    }

    //UseAppMimosiGeApi თავის debug logger-ს ხელფასის დარიცხვის რიცხვის ბრძანებების endpoint-ებსაც გადასცემს
    [Fact]
    public async Task UseAppMimosiGeApi_WithDebugLogger_LogsTheSalaryDayOrdersStep()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();
        var logger = new Mock<ILogger>();

        // Act
        app.UseAppMimosiGeApi(logger.Object);

        // Assert
        logger.Verify(
            l => l.Information("{MethodName} Started", nameof(SalaryDayOrdersEndpoints.UseSalaryDayOrdersEndpoints)),
            Times.Once);
    }

    //აპი ხელფასის დარიცხვის რიცხვის ბრძანებების endpoint-ებით; ბუღალტრის მენიუს უფლება hasRight-ია
    private static WebApplication AppWithRights(bool hasRight, Action<IServiceCollection> addHandler)
    {
        var rights = new Mock<IUserRightsRepository>();
        rights.Setup(r => r.GetDataTypeIdByKey(It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync(5);
        rights.Setup(r => r.CheckMenuRight(5, "Accountant", 5, 5, "salaryOrders", It.IsAny<CancellationToken>()))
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
        app.UseSalaryDayOrdersEndpoints(null);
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
