using BackendCarcass.Api.Filters;
using BackendCarcass.Application.Identity;
using BackendCarcass.Application.Rights;
using Microsoft.Extensions.Logging;
using SystemTools.SystemToolsShared;

namespace AppMimosiGe.WebApi.Filters;

//წვდომა მენიუს პუნქტის უფლებით: ვისაც მენიუში "ხელფასის ბრძანებები" უჩანს, მას ბრძანებების ნახვა, დაწერა, შეცვლა,
//წაშლა და ბეჭდვა შეუძლია. პუნქტი Admin-სა და Accountant-ს აქვს, Manager-ს არა (D228)
public sealed class UserMustHaveSalaryOrdersRightsFilter : UserMenuRightsFilter
{
    public const string MenuKey = "salaryOrders";

    // ReSharper disable once ConvertToPrimaryConstructor
    public UserMustHaveSalaryOrdersRightsFilter(IUserRightsRepository repo, IDatabaseAbstraction databaseAbstraction,
        ILogger<UserMustHaveSalaryOrdersRightsFilter> logger, ICurrentUser currentUser) : base([MenuKey], repo, logger,
        currentUser, databaseAbstraction)
    {
    }
}
