using BackendCarcass.Api.Filters;
using BackendCarcass.Application.Identity;
using BackendCarcass.Application.Rights;
using Microsoft.Extensions.Logging;
using SystemTools.SystemToolsShared;

namespace AppMimosiGe.WebApi.Filters;

//წვდომა მენიუს პუნქტის უფლებით: ვისაც მენიუში "უქმე დღეები" უჩანს, მას აღდგომის დღეების დაფიქსირება შეუძლია
public sealed class UserMustHaveHolidaysRightsFilter : UserMenuRightsFilter
{
    public const string MenuKey = "Holidays";

    // ReSharper disable once ConvertToPrimaryConstructor
    public UserMustHaveHolidaysRightsFilter(IUserRightsRepository repo, IDatabaseAbstraction databaseAbstraction,
        ILogger<UserMustHaveHolidaysRightsFilter> logger, ICurrentUser currentUser) : base([MenuKey], repo, logger,
        currentUser, databaseAbstraction)
    {
    }
}
