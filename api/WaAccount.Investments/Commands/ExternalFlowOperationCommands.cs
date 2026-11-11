using MediatR;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateExternalFlowOperationCommand(string UserId, ExternalFlowOperationRequest Request) : IRequest<int>;

public record UpdateExternalFlowOperationCommand(int OperationId, string UserId, ExternalFlowOperationRequest Request) : IRequest;

public class CreateExternalFlowOperationCommandHandler(
    ExternalFlowOperationWriteService operationWriteService) : IRequestHandler<CreateExternalFlowOperationCommand, int>
{
    public Task<int> Handle(CreateExternalFlowOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.CreateAsync(command.UserId, command.Request, cancellationToken);
    }
}

public class UpdateExternalFlowOperationCommandHandler(
    ExternalFlowOperationWriteService operationWriteService) : IRequestHandler<UpdateExternalFlowOperationCommand>
{
    public Task Handle(UpdateExternalFlowOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.UpdateAsync(command.OperationId, command.UserId, command.Request, cancellationToken);
    }
}
