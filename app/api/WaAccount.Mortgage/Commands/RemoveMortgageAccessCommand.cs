using MediatR;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Commands;

public record RemoveMortgageAccessCommand(int MortgageId, string UserId) : IRequest;

public class RemoveMortgageAccessCommandHandler(IMortgageRepository mortgageRepository) : IRequestHandler<RemoveMortgageAccessCommand>
{
    public async Task Handle(RemoveMortgageAccessCommand command, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        if (mortgage.OwnerId == command.UserId)
        {
            throw new InvalidOperationException("Cannot remove access from the mortgage owner.");
        }

        await mortgageRepository.RemoveUserAccessAsync(command.MortgageId, command.UserId, cancellationToken);
    }
}
