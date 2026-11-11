using MediatR;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateLoanInterestAccrualOperationCommand(string UserId, LoanInterestAccrualOperationRequest Request) : IRequest<int>;

public record UpdateLoanInterestAccrualOperationCommand(int OperationId, string UserId, LoanInterestAccrualOperationRequest Request) : IRequest;

public class CreateLoanInterestAccrualOperationCommandHandler(
    LoanInterestAccrualOperationWriteService operationWriteService) : IRequestHandler<CreateLoanInterestAccrualOperationCommand, int>
{
    public Task<int> Handle(CreateLoanInterestAccrualOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.CreateAsync(command.UserId, command.Request, cancellationToken);
    }
}

public class UpdateLoanInterestAccrualOperationCommandHandler(
    LoanInterestAccrualOperationWriteService operationWriteService) : IRequestHandler<UpdateLoanInterestAccrualOperationCommand>
{
    public Task Handle(UpdateLoanInterestAccrualOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.UpdateAsync(command.OperationId, command.UserId, command.Request, cancellationToken);
    }
}
