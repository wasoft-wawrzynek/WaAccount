using MediatR;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateTransferOperationCommand(string UserId, TransferOperationRequest Request) : IRequest<int>;

public record UpdateTransferOperationCommand(int OperationId, string UserId, TransferOperationRequest Request) : IRequest;

public class CreateTransferOperationCommandHandler(
    TransferOperationWriteService operationWriteService) : IRequestHandler<CreateTransferOperationCommand, int>
{
    public Task<int> Handle(CreateTransferOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.CreateAsync(command.UserId, command.Request, cancellationToken);
    }
}

public class UpdateTransferOperationCommandHandler(
    TransferOperationWriteService operationWriteService) : IRequestHandler<UpdateTransferOperationCommand>
{
    public Task Handle(UpdateTransferOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.UpdateAsync(command.OperationId, command.UserId, command.Request, cancellationToken);
    }
}
