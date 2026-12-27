using AppMimosiGeShared.Contracts.V1.Requests;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryDayOrders.CreateSalaryDayOrder;

//პასუხი ახალი ბრძანების იდენტიფიკატორია
public sealed record CreateSalaryDayOrderCommand(SalaryDayOrderRequest? Request) : ICommand<int>;
