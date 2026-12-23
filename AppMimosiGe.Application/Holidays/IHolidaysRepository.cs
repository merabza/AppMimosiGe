using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.Holidays;

/// <summary>
///     არასამუშაო დღეების რეპოზიტორია. რეალიზაცია AppMimosiGe.Infrastructure-შია
/// </summary>
public interface IHolidaysRepository
{
    //ყველა დღე, ოფიციალურიც და ცენტრისაც
    Task<List<HolidayData>> GetHolidays(CancellationToken cancellationToken = default);

    void AddHoliday(Holiday holiday);
}
