using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.WeekDaysOrders.CreateWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.DeleteWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrder;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrderPrint;
using AppMimosiGe.Application.WeekDaysOrders.GetWeekDaysOrders;
using AppMimosiGe.Application.WeekDaysOrders.UpdateWeekDaysOrder;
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

//ბრძანებები კვირის დღეების შესახებ: ოფიციალური და ცენტრის დასვენების დღეები (AppMimosiGe#16)
public static class WeekDaysOrdersEndpoints
{
    public static bool UseWeekDaysOrdersEndpoints(this IEndpointRouteBuilder endpoints, ILogger? debugLogger)
    {
        debugLogger?.Information("{MethodName} Started", nameof(UseWeekDaysOrdersEndpoints));

        RouteGroupBuilder group = endpoints.MapGroup(Routes.ApiBase + Routes.WeekDaysOrdersRoute.WeekDaysOrdersBase)
            .RequireAuthorization().AddEndpointFilter<UserMustHaveWeekDaysOrdersRightsFilter>();

        group.MapGet(Routes.WeekDaysOrdersRoute.List, GetList);
        group.MapGet(Routes.WeekDaysOrdersRoute.GetOne, GetOne);
        group.MapGet(Routes.WeekDaysOrdersRoute.Print, GetPrint);
        group.MapPost(Routes.WeekDaysOrdersRoute.Create, Create);
        group.MapPut(Routes.WeekDaysOrdersRoute.Update, Update);
        group.MapDelete(Routes.WeekDaysOrdersRoute.Delete, Delete);

        debugLogger?.Information("{MethodName} Finished", nameof(UseWeekDaysOrdersEndpoints));
        return true;
    }

    // GET api/v1/weekdaysorders
    internal static async Task<Results<Ok<List<WeekDaysOrderResponse>>, ProblemHttpResult>> GetList(
        IQueryHandler<GetWeekDaysOrdersQuery, List<WeekDaysOrderResponse>> handler,
        CancellationToken cancellationToken = default)
    {
        Result<List<WeekDaysOrderResponse>> result = await handler.Handle(new GetWeekDaysOrdersQuery(), cancellationToken);
        return result.Match<List<WeekDaysOrderResponse>, Results<Ok<List<WeekDaysOrderResponse>>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // GET api/v1/weekdaysorders/{orderId:int}
    internal static async Task<Results<Ok<WeekDaysOrderResponse>, ProblemHttpResult>> GetOne([FromRoute] int orderId,
        IQueryHandler<GetWeekDaysOrderQuery, WeekDaysOrderResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<WeekDaysOrderResponse> result = await handler.Handle(new GetWeekDaysOrderQuery(orderId), cancellationToken);
        return result.Match<WeekDaysOrderResponse, Results<Ok<WeekDaysOrderResponse>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // GET api/v1/weekdaysorders/{orderId:int}/print
    internal static async Task<Results<Ok<WeekDaysOrderPrintResponse>, ProblemHttpResult>> GetPrint(
        [FromRoute] int orderId, IQueryHandler<GetWeekDaysOrderPrintQuery, WeekDaysOrderPrintResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<WeekDaysOrderPrintResponse> result = await handler.Handle(new GetWeekDaysOrderPrintQuery(orderId), cancellationToken);
        return result.Match<WeekDaysOrderPrintResponse, Results<Ok<WeekDaysOrderPrintResponse>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // POST api/v1/weekdaysorders
    internal static async Task<Results<Ok<int>, ProblemHttpResult>> Create([FromBody] WeekDaysOrderRequest request,
        ICommandHandler<CreateWeekDaysOrderCommand, int> handler, CancellationToken cancellationToken = default)
    {
        Result<int> result = await handler.Handle(new CreateWeekDaysOrderCommand(request), cancellationToken);
        return result.Match<int, Results<Ok<int>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // PUT api/v1/weekdaysorders/{orderId:int}
    internal static async Task<Results<Ok, ProblemHttpResult>> Update([FromRoute] int orderId,
        [FromBody] WeekDaysOrderRequest request, ICommandHandler<UpdateWeekDaysOrderCommand> handler,
        CancellationToken cancellationToken = default)
    {
        Result result = await handler.Handle(new UpdateWeekDaysOrderCommand(orderId, request), cancellationToken);
        return result.Match<Results<Ok, ProblemHttpResult>>(() => TypedResults.Ok(),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // DELETE api/v1/weekdaysorders/{orderId:int}
    internal static async Task<Results<Ok, ProblemHttpResult>> Delete([FromRoute] int orderId,
        ICommandHandler<DeleteWeekDaysOrderCommand> handler, CancellationToken cancellationToken = default)
    {
        Result result = await handler.Handle(new DeleteWeekDaysOrderCommand(orderId), cancellationToken);
        return result.Match<Results<Ok, ProblemHttpResult>>(() => TypedResults.Ok(),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }
}
