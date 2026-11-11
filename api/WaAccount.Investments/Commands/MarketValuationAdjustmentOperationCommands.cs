using MediatR;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateMarketValuationAdjustmentOperationCommand(string UserId, MarketValuationAdjustmentOperationRequest Request) : IRequest<int>;

public record UpdateMarketValuationAdjustmentOperationCommand(int OperationId, string UserId, MarketValuationAdjustmentOperationRequest Request) : IRequest;

public class CreateMarketValuationAdjustmentOperationCommandHandler(
    MarketValuationAdjustmentOperationWriteService operationWriteService) : IRequestHandler<CreateMarketValuationAdjustmentOperationCommand, int>
{
    public Task<int> Handle(CreateMarketValuationAdjustmentOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.CreateAsync(command.UserId, command.Request, cancellationToken);
    }
}

public class UpdateMarketValuationAdjustmentOperationCommandHandler(
    MarketValuationAdjustmentOperationWriteService operationWriteService) : IRequestHandler<UpdateMarketValuationAdjustmentOperationCommand>
{
    public Task Handle(UpdateMarketValuationAdjustmentOperationCommand command, CancellationToken cancellationToken)
    {
        return operationWriteService.UpdateAsync(command.OperationId, command.UserId, command.Request, cancellationToken);
    }
}
