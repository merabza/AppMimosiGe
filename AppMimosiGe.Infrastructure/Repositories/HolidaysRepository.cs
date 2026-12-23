using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Holidays;
using AppMimosiGe.Application.Salary.Models;
using Microsoft.EntityFrameworkCore;
using MimosiGeCore.Application.Abstractions;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Infrastructure.Repositories;

public sealed class HolidaysRepository(IMimosiGeDbContext context) : IHolidaysRepository
{
    public Task<List<HolidayData>> GetHolidays(CancellationToken cancellationToken = default)
    {
        return context.Holidays.AsNoTracking().Select(h => new HolidayData(h.HolidayDate, h.IsYearly, h.ValidTo))
            .ToListAsync(cancellationToken);
    }

    public void AddHoliday(Holiday holiday)
    {
        context.Holidays.Add(holiday);
    }
}
