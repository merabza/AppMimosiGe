using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.DeleteSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrder;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrderFormLookups;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrderPrint;
using AppMimosiGe.Application.SalaryOrders.GetSalaryOrders;
using AppMimosiGe.Application.SalaryOrders.UpdateSalaryOrder;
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

//ხელფასის ბრძანებები: ყოველთვიური ხელფასის დანიშვნა და მოხსნა (D223–D230)
public static class SalaryOrdersEndpoints
{
    public static bool UseSalaryOrdersEndpoints(this IEndpointRouteBuilder endpoints, ILogger? debugLogger)
    {
        debugLogger?.Information("{MethodName} Started", nameof(UseSalaryOrdersEndpoints));

        RouteGroupBuilder group = endpoints.MapGroup(Routes.ApiBase + Routes.SalaryOrdersRoute.SalaryOrdersBase)
            .RequireAuthorization().AddEndpointFilter<UserMustHaveSalaryOrdersRightsFilter>();

        group.MapGet(Routes.SalaryOrdersRoute.List, GetList);
        group.MapGet(Routes.SalaryOrdersRoute.FormLookups, GetFormLookups);
        group.MapGet(Routes.SalaryOrdersRoute.GetOne, GetOne);
        group.MapGet(Routes.SalaryOrdersRoute.Print, GetPrint);
        group.MapPost(Routes.SalaryOrdersRoute.Create, Create);
        group.MapPut(Routes.SalaryOrdersRoute.Update, Update);
        group.MapDelete(Routes.SalaryOrdersRoute.Delete, Delete);

        debugLogger?.Information("{MethodName} Finished", nameof(UseSalaryOrdersEndpoints));
        return true;
    }

    // GET api/v1/salaryorders
    internal static async Task<Results<Ok<List<SalaryOrderRowResponse>>, ProblemHttpResult>> GetList(
        IQueryHandler<GetSalaryOrdersQuery, List<SalaryOrderRowResponse>> handler,
        CancellationToken cancellationToken = default)
    {
        Result<List<SalaryOrderRowResponse>> result =
            await handler.Handle(new GetSalaryOrdersQuery(), cancellationToken);
        return result
            .Match<List<SalaryOrderRowResponse>, Results<Ok<List<SalaryOrderRowResponse>>, ProblemHttpResult>>(
                success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // GET api/v1/salaryorders/formlookups
    internal static async Task<Results<Ok<SalaryOrderFormLookupsResponse>, ProblemHttpResult>> GetFormLookups(
        IQueryHandler<GetSalaryOrderFormLookupsQuery, SalaryOrderFormLookupsResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<SalaryOrderFormLookupsResponse> result =
            await handler.Handle(new GetSalaryOrderFormLookupsQuery(), cancellationToken);
        return result
            .Match<SalaryOrderFormLookupsResponse, Results<Ok<SalaryOrderFormLookupsResponse>, ProblemHttpResult>>(
                success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // GET api/v1/salaryorders/{orderId:int}
    internal static async Task<Results<Ok<SalaryOrderResponse>, ProblemHttpResult>> GetOne([FromRoute] int orderId,
        IQueryHandler<GetSalaryOrderQuery, SalaryOrderResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<SalaryOrderResponse> result = await handler.Handle(new GetSalaryOrderQuery(orderId), cancellationToken);
        return result.Match<SalaryOrderResponse, Results<Ok<SalaryOrderResponse>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // GET api/v1/salaryorders/{orderId:int}/print
    internal static async Task<Results<Ok<SalaryOrderPrintResponse>, ProblemHttpResult>> GetPrint(
        [FromRoute] int orderId, IQueryHandler<GetSalaryOrderPrintQuery, SalaryOrderPrintResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<SalaryOrderPrintResponse> result =
            await handler.Handle(new GetSalaryOrderPrintQuery(orderId), cancellationToken);
        return result.Match<SalaryOrderPrintResponse, Results<Ok<SalaryOrderPrintResponse>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // POST api/v1/salaryorders
    internal static async Task<Results<Ok<int>, ProblemHttpResult>> Create([FromBody] SalaryOrderRequest request,
        ICommandHandler<CreateSalaryOrderCommand, int> handler, CancellationToken cancellationToken = default)
    {
        Result<int> result = await handler.Handle(new CreateSalaryOrderCommand(request), cancellationToken);
        return result.Match<int, Results<Ok<int>, ProblemHttpResult>>(success => TypedResults.Ok(success),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // PUT api/v1/salaryorders/{orderId:int}
    internal static async Task<Results<Ok, ProblemHttpResult>> Update([FromRoute] int orderId,
        [FromBody] SalaryOrderRequest request, ICommandHandler<UpdateSalaryOrderCommand> handler,
        CancellationToken cancellationToken = default)
    {
        Result result = await handler.Handle(new UpdateSalaryOrderCommand(orderId, request), cancellationToken);
        return result.Match<Results<Ok, ProblemHttpResult>>(() => TypedResults.Ok(),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }

    // DELETE api/v1/salaryorders/{orderId:int}
    internal static async Task<Results<Ok, ProblemHttpResult>> Delete([FromRoute] int orderId,
        ICommandHandler<DeleteSalaryOrderCommand> handler, CancellationToken cancellationToken = default)
    {
        Result result = await handler.Handle(new DeleteSalaryOrderCommand(orderId), cancellationToken);
        return result.Match<Results<Ok, ProblemHttpResult>>(() => TypedResults.Ok(),
            failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }
}
