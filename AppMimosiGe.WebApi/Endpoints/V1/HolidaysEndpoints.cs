using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Holidays.RegisterEasterDays;
using AppMimosiGe.WebApi.Filters;
using AppMimosiGeShared.Contracts.V1.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Serilog;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.SharedKernel;
using WebSystemTools.WebApi.Abstractions.Infrastructure;
using Routes = AppMimosiGeShared.Contracts.V1.Routes.AppMimosiGeApiRoutes;

namespace AppMimosiGe.WebApi.Endpoints.V1;

//უქმე დღეები: აღდგომის დღეების დაფიქსირება (AppMimosiGe#16). თავად ცხრილს carcass-ის masterdata ემსახურება
public static class HolidaysEndpoints
{
    public static bool UseHolidaysEndpoints(this IEndpointRouteBuilder endpoints, ILogger? debugLogger)
    {
        debugLogger?.Information("{MethodName} Started", nameof(UseHolidaysEndpoints));

        RouteGroupBuilder group = endpoints.MapGroup(Routes.ApiBase + Routes.HolidaysRoute.HolidaysBase)
            .RequireAuthorization().AddEndpointFilter<UserMustHaveHolidaysRightsFilter>();

        group.MapPost(Routes.HolidaysRoute.Easter, RegisterEasterDays);

        debugLogger?.Information("{MethodName} Finished", nameof(UseHolidaysEndpoints));
        return true;
    }

    // POST api/v1/holidays/easter
    internal static async Task<Results<Ok<EasterDaysResponse>, ProblemHttpResult>> RegisterEasterDays(
        ICommandHandler<RegisterEasterDaysCommand, EasterDaysResponse> handler,
        CancellationToken cancellationToken = default)
    {
        Result<EasterDaysResponse> result = await handler.Handle(new RegisterEasterDaysCommand(), cancellationToken);
        return result.Match<EasterDaysResponse, Results<Ok<EasterDaysResponse>, ProblemHttpResult>>(
            success => TypedResults.Ok(success), failure => (ProblemHttpResult)CustomResults.Problem(failure));
    }
}
