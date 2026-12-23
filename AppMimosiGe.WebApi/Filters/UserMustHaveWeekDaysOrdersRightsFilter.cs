using BackendCarcass.Api.Filters;
using BackendCarcass.Application.Identity;
using BackendCarcass.Application.Rights;
using Microsoft.Extensions.Logging;
using SystemTools.SystemToolsShared;

namespace AppMimosiGe.WebApi.Filters;

//წვდომა მენიუს პუნქტის უფლებით: ვისაც მენიუში "კვირის დღეების ბრძანებები" უჩანს, მას ბრძანებების ნახვა, დაწერა, შეცვლა,
//წაშლა და ბეჭდვა შეუძლია. პუნქტი Admin-სა და Accountant-ს აქვს, Manager-ს არა (AppMimosiGe#16)
public sealed class UserMustHaveWeekDaysOrdersRightsFilter : UserMenuRightsFilter
{
    public const string MenuKey = "weekDaysOrders";

    // ReSharper disable once ConvertToPrimaryConstructor
    public UserMustHaveWeekDaysOrdersRightsFilter(IUserRightsRepository repo, IDatabaseAbstraction databaseAbstraction,
        ILogger<UserMustHaveWeekDaysOrdersRightsFilter> logger, ICurrentUser currentUser) : base([MenuKey], repo, logger,
        currentUser, databaseAbstraction)
    {
    }
}
