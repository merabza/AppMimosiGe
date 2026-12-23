using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Holidays.Models;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.V1.Responses;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.Holidays.RegisterEasterDays;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class RegisterEasterDaysCommandHandler(
    IHolidaysRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RegisterEasterDaysCommand, EasterDaysResponse>
{
    //შრომის კოდექსის 30-ე მუხლის სააღდგომო დღეები აღდგომის დღიდან დათვლით
    private static readonly (int Offset, string Name)[] EasterDays =
    [
        (-2, "დიდი პარასკევი"), (-1, "დიდი შაბათი"), (0, "აღდგომა"), (1, "მიცვალებულთა მოხსენიების დღე")
    ];

    //მიმდინარე წლის ოთხი დღე: ახალი დღე ოფიციალურია და „ჩვენი“ არა (ცენტრის დასვენებას მომხმარებელი თავად მონიშნავს).
    //უკვე დაფიქსირებული თარიღი, ყოველწლიურიც, უცვლელი რჩება, ამიტომ განმეორებით გაშვება არაფერს ცვლის
    public async Task<Result<EasterDaysResponse>> Handle(RegisterEasterDaysCommand command,
        CancellationToken cancellationToken)
    {
        int year = timeProvider.GetLocalNow().Year;
        DateTime easter = OrthodoxEaster.DateOf(year);
        List<HolidayData> holidays = await repository.GetHolidays(cancellationToken);
        List<EasterDayResponse> days =
        [
            .. EasterDays.Select(x => (Date: easter.AddDays(x.Offset), x.Name)).Select(x =>
                new EasterDayResponse(x.Date, x.Name, !WorkingDays.IsHoliday(x.Date, holidays)))
        ];
        foreach (EasterDayResponse day in days.Where(x => x.IsAdded))
        {
            repository.AddHoliday(new Holiday
            {
                HolidayName = day.Name, HolidayDate = day.Date, IsOfficial = true, IsOwn = false
            });
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new EasterDaysResponse(year, days);
    }
}
