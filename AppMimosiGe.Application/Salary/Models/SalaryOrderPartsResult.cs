using System.Collections.Generic;

namespace AppMimosiGe.Application.Salary.Models;

/// <summary>
///     ბრძანებების მდგენელები და ბრძანებები, რომლებითაც უწყისი დაითვალა (D230)
/// </summary>
public sealed record SalaryOrderPartsResult(
    IReadOnlyList<CalculatedSalaryOrderPart> Parts,
    IReadOnlyList<int> UsedOrderIds);
