using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryDayOrders.CreateSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.DeleteSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrder;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrderPrint;
using AppMimosiGe.Application.SalaryDayOrders.GetSalaryDayOrders;
using AppMimosiGe.Application.SalaryDayOrders.UpdateSalaryDayOrder;
using AppMimosiGe.WebApi.Filters;
using AppMimosiGeShared.Contracts.V1.Requests;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Serilog;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;
using WebSystemTools.WebApi.Abstractions.Infrastructure;
using Routes = AppMimosiGeShared.Contracts.V1.Routes.AppMimosiGeApiRoutes;

namespace AppMimosiGe.WebApi.Endpoints.V1;

//ხელფასის დარიცხვის რიცხვის ბრძანებები (AppMimosiGe#15); უფლება ხელფასის სხვა ბრძანებებისაა: ისინი ერთ გვერდზეა
public static class SalaryDayOrdersEndpoints
{
    public static bool UseSalaryDayOrdersEndpoints(this IEndpointRouteBuilder endpoints, ILogger? debugLogger)
    {
        debugLogger?.Information("{MethodName} Started", nameof(UseSalaryDayOrdersEndpoints));

        RouteGroupBuilder group = endpoints.MapGroup(Routes.ApiBase + Routes.SalaryDayOrdersRoute.SalaryDayOrdersBase)
            .RequireAuthorization().AddEndpointFilter<UserMustHaveSalaryOrdersRightsFilter>();

        group.MapGet(Routes.SalaryDayOrdersRoute.List, GetList);
        group.MapGet(Routes.SalaryDayOrdersRoute.GetOne, GetOne);
        group.MapGet(Routes.SalaryDayOrdersRoute.Print, GetPrint);
        group.MapPost(Routes.SalaryDayOrdersRoute.Create, Create);
        group.MapPut(Routes.SalaryDayOrdersRoute.Update, Update);
        group.MapDelete(Routes.SalaryDayOrdersRoute.Delete, Delete);

        debugLogger?.Information("{MethodName} Finished", nameof(UseSalaryDayOrdersEndpoints));
        return true;
    }

    // GET api/v1/salarydayorders
    internal static async Task<Results<Ok<List<SalaryDayOrderResponse>>, ProblemHttpResult>> GetList(
        IQueryHandler<GetSalaryDayOrdersQuery, List<SalaryDayOrderResponse>> handler,
        CancellationToken cancellationToken = default)
    {
        Result<List<SalaryDayOrderResponse>> result =
            await handler.Handle(new GetSalaryDayOrdersQuery(), cancellationToken);
        return result
            .Match<List<SalaryDayOrderResponse>, Results<Ok<List<SalaryDayOrderResponse>>, ProblemHttpResult>>(
                success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }
    // GET api/v1/salarydayorders/{orderId:int}
    internal static async Task<Results<Ok<SalaryDayOrderResponse>, ProblemHttpResult>> GetOne([FromRoute] int orderId,
        IQueryHandler<GetSalaryDayOrderQuery, SalaryDayOrderResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<SalaryDayOrderResponse> result = await handler.Handle(new GetSalaryDayOrderQuery(orderId), cancellationToken);
        return result.Match<SalaryDayOrderResponse, Results<Ok<SalaryDayOrderResponse>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // GET api/v1/salarydayorders/{orderId:int}/print
    internal static async Task<Results<Ok<SalaryDayOrderPrintResponse>, ProblemHttpResult>> GetPrint(
        [FromRoute] int orderId, IQueryHandler<GetSalaryDayOrderPrintQuery, SalaryDayOrderPrintResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<SalaryDayOrderPrintResponse> result =
            await handler.Handle(new GetSalaryDayOrderPrintQuery(orderId), cancellationToken);
        return result.Match<SalaryDayOrderPrintResponse, Results<Ok<SalaryDayOrderPrintResponse>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // POST api/v1/salarydayorders
    internal static async Task<Results<Ok<int>, ProblemHttpResult>> Create([FromBody] SalaryDayOrderRequest request,
        ICommandHandler<CreateSalaryDayOrderCommand, int> handler, CancellationToken cancellationToken = default)
    {
        Result<int> result = await handler.Handle(new CreateSalaryDayOrderCommand(request), cancellationToken);
        return result.Match<int, Results<Ok<int>, ProblemHttpResult>>(success => TypedResults.Ok(success),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // PUT api/v1/salarydayorders/{orderId:int}
    internal static async Task<Results<Ok, ProblemHttpResult>> Update([FromRoute] int orderId,
        [FromBody] SalaryDayOrderRequest request, ICommandHandler<UpdateSalaryDayOrderCommand> handler,
        CancellationToken cancellationToken = default)
    {
        Result result = await handler.Handle(new UpdateSalaryDayOrderCommand(orderId, request), cancellationToken);
        return result.Match<Results<Ok, ProblemHttpResult>>(() => TypedResults.Ok(),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // DELETE api/v1/salarydayorders/{orderId:int}
    internal static async Task<Results<Ok, ProblemHttpResult>> Delete([FromRoute] int orderId,
        ICommandHandler<DeleteSalaryDayOrderCommand> handler, CancellationToken cancellationToken = default)
    {
        Result result = await handler.Handle(new DeleteSalaryDayOrderCommand(orderId), cancellationToken);
        return result.Match<Results<Ok, ProblemHttpResult>>(() => TypedResults.Ok(),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }
}
