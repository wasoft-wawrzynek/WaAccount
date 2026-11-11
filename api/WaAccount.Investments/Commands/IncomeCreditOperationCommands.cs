using MediatR;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateIncomeCreditOperationCommand(string UserId, IncomeCreditOperationRequest Request) : IRequest<int>;

public record UpdateIncomeCreditOperationCommand(int OperationId, string UserId, IncomeCreditOperationRequest Request) : IRequest;

public class CreateIncomeCreditOperationCommandHandler(
    IncomeCreditOperationWriteService operationWriteService) : IRequestHandler<CreateIncomeCreditOperationCommand, int>
{
    public Task<int> Handle(CreateIncomeCreditOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.CreateAsync(command.UserId, command.Request, cancellationToken);
    }
}

public class UpdateIncomeCreditOperationCommandHandler(
    IncomeCreditOperationWriteService operationWriteService) : IRequestHandler<UpdateIncomeCreditOperationCommand>
{
    public Task Handle(UpdateIncomeCreditOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.UpdateAsync(command.OperationId, command.UserId, command.Request, cancellationToken);
    }
}
