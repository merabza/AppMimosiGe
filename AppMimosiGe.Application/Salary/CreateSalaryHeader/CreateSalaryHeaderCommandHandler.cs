using System;
using System.Threading;
using System.Threading.Tasks;
using AppMimosiGe.Application.Salary.Models;
using AppMimosiGeShared.Contracts.Errors;
using AppMimosiGeShared.Contracts.V1.Requests;
using MimosiGeCore.Domain.Models;
using SystemTools.Application.Abstractions.Messaging;
using SystemTools.Domain.Abstractions;
using SystemTools.SharedKernel;

namespace AppMimosiGe.Application.Salary.CreateSalaryHeader;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class CreateSalaryHeaderCommandHandler(ISalaryRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<CreateSalaryHeaderCommand, int>
{
    public async Task<Result<int>> Handle(CreateSalaryHeaderCommand command, CancellationToken cancellationToken)
    {
        //ვალიდატორი (ValidationDecorator) Request-ის null-ობას უკვე ამოწმებს
        SalaryHeaderRequest request = command.Request!;
        DateTime salaryMonth = SalaryCalculator.MonthStart(request.ShSalaryMonth);
        if (await repository.MonthHasHeader(salaryMonth, null, cancellationToken))
        {
            return SalaryErrors.SalaryMonthHasHeader;
        }

        var header = new SalaryHeader
        {
            ShSalaryMonth = salaryMonth,
            ShChargeDate = request.ShChargeDate.Date,
            ShTransferDate = request.ShTransferDate.Date
        };
        repository.AddHeader(header);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return header.ShId;
    }
}
