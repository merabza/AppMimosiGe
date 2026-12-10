using AppMimosiGeShared.Contracts.V1.Requests;
using SystemTools.Application.Abstractions.Messaging;

namespace AppMimosiGe.Application.SalaryOrders.CreateSalaryOrder;

//პასუხი ახალი ბრძანების იდენტიფიკატორია
public sealed record CreateSalaryOrderCommand(SalaryOrderRequest? Request) : ICommand<int>;
