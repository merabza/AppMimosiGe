using AppMimosiGeShared.Contracts.V1.Responses;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.Holidays.RegisterEasterDays;

public sealed record RegisterEasterDaysCommand : ICommand<EasterDaysResponse>;
