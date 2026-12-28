using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.DeleteSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrderFormLookups;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrderPrint;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrders;
using AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;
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

public sealed class SalaryOrdersEndpointsTests
{
    private static readonly DateTime First = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static readonly SalaryOrderRequest Request = new()
    {
        OrderType = 1,
        OrderDate = First,
        TeacherContractId = 1,
        SalaryPartTypeId = 8,
        GrossAmount = 1250m,
        WorkingWeekDayIds = [1, 2, 3, 4, 5]
    };

    private static readonly SalaryOrderPrintResponse Print = new(5, 1, "26.5", First, First, "ორგანიზაცია",
        "დირექტორი", "ხელმომწერი", "Ann Alpha", "T1", "ხელფასი", 1250m, 25m, 245m, 980m, [1, 2], null, null, null);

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
        List<SalaryOrderRowResponse> rows = [];

        // Act
        Results<Ok<List<SalaryOrderRowResponse>>, ProblemHttpResult> result = await SalaryOrdersEndpoints.GetList(
            QueryHandler<GetSalaryOrdersQuery, List<SalaryOrderRowResponse>>(rows).Object);

        // Assert
        Assert.Same(rows, Assert.IsType<Ok<List<SalaryOrderRowResponse>>>(result.Result).Value);
    }

    [Fact]
    public async Task GetFormLookups_Success_ReturnsOk()
    {
        // Arrange
        var lookups = new SalaryOrderFormLookupsResponse([], [], [], []);

        // Act
        Results<Ok<SalaryOrderFormLookupsResponse>, ProblemHttpResult> result =
            await SalaryOrdersEndpoints.GetFormLookups(
                QueryHandler<GetSalaryOrderFormLookupsQuery, SalaryOrderFormLookupsResponse>(lookups).Object);

        // Assert
        Assert.Same(lookups, Assert.IsType<Ok<SalaryOrderFormLookupsResponse>>(result.Result).Value);
    }

    [Fact]
    public async Task GetOne_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        var order = new SalaryOrderResponse(5, 1, "26.5", First, First, 1, null, 8, 1250m, 25m, 245m, 980m, [1, 2], null,
            false);
        Mock<IQueryHandler<GetSalaryOrderQuery, SalaryOrderResponse>> handler =
            QueryHandler<GetSalaryOrderQuery, SalaryOrderResponse>(order);

        // Act
        Results<Ok<SalaryOrderResponse>, ProblemHttpResult> result =
            await SalaryOrdersEndpoints.GetOne(5, handler.Object);

        // Assert
        Assert.Same(order, Assert.IsType<Ok<SalaryOrderResponse>>(result.Result).Value);
        handler.Verify(h => h.Handle(new GetSalaryOrderQuery(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task GetOne_NotFound_Returns404()
    {
        // Act
        Results<Ok<SalaryOrderResponse>, ProblemHttpResult> result = await SalaryOrdersEndpoints.GetOne(5,
            QueryHandler<GetSalaryOrderQuery, SalaryOrderResponse>(SalaryOrderErrors.SalaryOrderNotFound).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task GetPrint_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        Mock<IQueryHandler<GetSalaryOrderPrintQuery, SalaryOrderPrintResponse>> handler =
            QueryHandler<GetSalaryOrderPrintQuery, SalaryOrderPrintResponse>(Print);

        // Act
        Results<Ok<SalaryOrderPrintResponse>, ProblemHttpResult> result =
            await SalaryOrdersEndpoints.GetPrint(5, handler.Object);

        // Assert
        Assert.Same(Print, Assert.IsType<Ok<SalaryOrderPrintResponse>>(result.Result).Value);
        handler.Verify(h => h.Handle(new GetSalaryOrderPrintQuery(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task GetPrint_NotFound_Returns404()
    {
        // Act
        Results<Ok<SalaryOrderPrintResponse>, ProblemHttpResult> result = await SalaryOrdersEndpoints.GetPrint(5,
            QueryHandler<GetSalaryOrderPrintQuery, SalaryOrderPrintResponse>(SalaryOrderErrors.SalaryOrderNotFound)
                .Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task Create_Success_ReturnsTheIdAndPassesTheRequest()
    {
        // Arrange
        Mock<ICommandHandler<CreateSalaryOrderCommand, int>> handler =
            CommandHandler<CreateSalaryOrderCommand, int>(5);

        // Act
        Results<Ok<int>, ProblemHttpResult> result = await SalaryOrdersEndpoints.Create(Request, handler.Object);

        // Assert
        Assert.Equal(5, Assert.IsType<Ok<int>>(result.Result).Value);
        handler.Verify(h => h.Handle(new CreateSalaryOrderCommand(Request), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Create_InvalidRequest_Returns400()
    {
        // Act
        Results<Ok<int>, ProblemHttpResult> result = await SalaryOrdersEndpoints.Create(Request,
            CommandHandler<CreateSalaryOrderCommand, int>(SalaryOrderErrors.GrossAmountIsNotRounded(1235m)).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task Update_Success_ReturnsOkAndPassesTheIdAndRequest()
    {
        // Arrange
        Mock<ICommandHandler<UpdateSalaryOrderCommand>> handler =
            CommandHandler<UpdateSalaryOrderCommand>(Result.Success());

        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryOrdersEndpoints.Update(5, Request, handler.Object);

        // Assert
        Assert.IsType<Ok>(result.Result);
        handler.Verify(h => h.Handle(new UpdateSalaryOrderCommand(5, Request), It.IsAny<CancellationToken>()));
    }

    //D230: ჩაკეტილი ბრძანება
    [Fact]
    public async Task Update_LockedOrder_Returns409()
    {
        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryOrdersEndpoints.Update(5, Request,
            CommandHandler<UpdateSalaryOrderCommand>(Result.Failure(SalaryOrderErrors.OrderIsLocked(First, First)))
                .Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task Delete_Success_ReturnsOkAndPassesTheId()
    {
        // Arrange
        Mock<ICommandHandler<DeleteSalaryOrderCommand>> handler =
            CommandHandler<DeleteSalaryOrderCommand>(Result.Success());

        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryOrdersEndpoints.Delete(5, handler.Object);

        // Assert
        Assert.IsType<Ok>(result.Result);
        handler.Verify(h => h.Handle(new DeleteSalaryOrderCommand(5), It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Delete_NotFound_Returns404()
    {
        // Act
        Results<Ok, ProblemHttpResult> result = await SalaryOrdersEndpoints.Delete(5,
            CommandHandler<DeleteSalaryOrderCommand>(Result.Failure(SalaryOrderErrors.SalaryOrderNotFound)).Object);

        // Assert
        AssertProblem(result.Result, StatusCodes.Status404NotFound);
    }

    //რუკაზე მიბმული endpoint ჯერ ჯგუფის ფილტრს უშვებს (მენიუ „ხელფასის ბრძანებები“, D228): უფლების გარეშე 403-ია და
    //handler-ი არ ეშვება. ფილტრი ჯგუფზეა, ამიტომ query-საც და command-საც იცავს
    [Theory]
    [InlineData(false, StatusCodes.Status403Forbidden, 0)]
    [InlineData(true, StatusCodes.Status200OK, 1)]
    public async Task GetPrint_RunsOnlyWithTheSalaryOrdersMenuRight(bool hasRight, int statusCode, int handledTimes)
    {
        // Arrange
        Mock<IQueryHandler<GetSalaryOrderPrintQuery, SalaryOrderPrintResponse>> handler =
            QueryHandler<GetSalaryOrderPrintQuery, SalaryOrderPrintResponse>(Print);
        await using WebApplication app = AppWithRights(hasRight, services => services.AddSingleton(handler.Object));
        DefaultHttpContext httpContext = HttpRequest(app, HttpMethods.Get);

        // Act
        await Endpoint(app, "api/v1/salaryorders/{orderId:int}/print", HttpMethods.Get)(httpContext);

        // Assert
        Assert.Equal(statusCode, httpContext.Response.StatusCode);
        handler.Verify(h => h.Handle(new GetSalaryOrderPrintQuery(5), It.IsAny<CancellationToken>()),
            Times.Exactly(handledTimes));
    }

    [Theory]
    [InlineData(false, StatusCodes.Status403Forbidden, 0)]
    [InlineData(true, StatusCodes.Status200OK, 1)]
    public async Task Delete_RunsOnlyWithTheSalaryOrdersMenuRight(bool hasRight, int statusCode, int handledTimes)
    {
        // Arrange
        Mock<ICommandHandler<DeleteSalaryOrderCommand>> handler =
            CommandHandler<DeleteSalaryOrderCommand>(Result.Success());
        await using WebApplication app = AppWithRights(hasRight, services => services.AddSingleton(handler.Object));
        DefaultHttpContext httpContext = HttpRequest(app, HttpMethods.Delete);

        // Act
        await Endpoint(app, "api/v1/salaryorders/{orderId:int}", HttpMethods.Delete)(httpContext);

        // Assert
        Assert.Equal(statusCode, httpContext.Response.StatusCode);
        handler.Verify(h => h.Handle(new DeleteSalaryOrderCommand(5), It.IsAny<CancellationToken>()),
            Times.Exactly(handledTimes));
    }

    //SPA-ს მიერ გამოძახებული route-ები თავისი HTTP მეთოდებით
    [Theory]
    [InlineData("api/v1/salaryorders/", "GET")]
    [InlineData("api/v1/salaryorders/formlookups", "GET")]
    [InlineData("api/v1/salaryorders/{orderId:int}", "GET")]
    [InlineData("api/v1/salaryorders/{orderId:int}/print", "GET")]
    [InlineData("api/v1/salaryorders/", "POST")]
    [InlineData("api/v1/salaryorders/{orderId:int}", "PUT")]
    [InlineData("api/v1/salaryorders/{orderId:int}", "DELETE")]
    public async Task UseAppMimosiGeApi_MapsSalaryOrdersEndpoints(string pattern, string method)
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
    public async Task UseSalaryOrdersEndpoints_MapsSevenEndpointsThatRequireAuthorization()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();

        // Act
        Assert.True(app.UseSalaryOrdersEndpoints(null));

        // Assert
        List<RouteEndpoint> endpoints = EndpointsTestApp.MappedEndpoints(app);
        Assert.Equal(7, endpoints.Count);
        Assert.All(endpoints, e => Assert.NotEmpty(e.Metadata.GetOrderedMetadata<IAuthorizeData>()));
    }

    [Fact]
    public async Task UseSalaryOrdersEndpoints_WithDebugLogger_LogsStartAndFinish()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();
        var logger = new Mock<ILogger>();

        // Act
        app.UseSalaryOrdersEndpoints(logger.Object);

        // Assert
        logger.Verify(
            l => l.Information("{MethodName} Started", nameof(SalaryOrdersEndpoints.UseSalaryOrdersEndpoints)),
            Times.Once);
        logger.Verify(
            l => l.Information("{MethodName} Finished", nameof(SalaryOrdersEndpoints.UseSalaryOrdersEndpoints)),
            Times.Once);
    }

    //UseAppMimosiGeApi თავის debug logger-ს ხელფასის ბრძანებების endpoint-ებსაც გადასცემს
    [Fact]
    public async Task UseAppMimosiGeApi_WithDebugLogger_LogsTheSalaryOrdersStep()
    {
        // Arrange
        await using WebApplication app = EndpointsTestApp.Build();
        var logger = new Mock<ILogger>();

        // Act
        app.UseAppMimosiGeApi(logger.Object);

        // Assert
        logger.Verify(
            l => l.Information("{MethodName} Started", nameof(SalaryOrdersEndpoints.UseSalaryOrdersEndpoints)),
            Times.Once);
    }

    //აპი ხელფასის ბრძანებების endpoint-ებით; ბუღალტრის მენიუს უფლება hasRight-ია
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
        app.UseSalaryOrdersEndpoints(null);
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
