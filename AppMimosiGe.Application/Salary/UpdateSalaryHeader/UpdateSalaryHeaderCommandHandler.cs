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

namespace AppMimosiGe.Application.Salary.UpdateSalaryHeader;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class UpdateSalaryHeaderCommandHandler(ISalaryRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateSalaryHeaderCommand>
{
    //თვის ან თარიღის შეცვლა გამოთვლილ სტრიქონებს არ ცვლის: ახალი თვით ხელახლა გამოთვლაა საჭირო (Access-იც ასე იყო)
    public async Task<Result> Handle(UpdateSalaryHeaderCommand command, CancellationToken cancellationToken)
    {
        SalaryHeader? header = await repository.GetHeaderForChange(command.ShId, cancellationToken);
        if (header is null)
        {
            return Result.Failure(SalaryErrors.SalaryHeaderNotFound);
        }

        SalaryHeaderRequest request = command.Request!;
        DateTime salaryMonth = SalaryCalculator.MonthStart(request.ShSalaryMonth);
        if (await repository.MonthHasHeader(salaryMonth, header.ShId, cancellationToken))
        {
            return Result.Failure(SalaryErrors.SalaryMonthHasHeader);
        }

        header.ShSalaryMonth = salaryMonth;
        header.ShChargeDate = request.ShChargeDate.Date;
        header.ShTransferDate = request.ShTransferDate.Date;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
