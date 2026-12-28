using System;
using MimosiGeCore.Domain.Models;

namespace AppMimosiGe.Application.SalaryOrders.Models;

/// <summary>
///     თანამშრომლის (ადამიანის, მისი ყველა კონტრაქტით) დაუბეგრავი მინიმუმის ან მისი გაუქმების ბრძანება (AppMimosiGe#17)
/// </summary>
public sealed record EmployeeTaxFreeOrder(int OrderId, string Number, ESalaryOrderType OrderType, DateTime OrderDate);
