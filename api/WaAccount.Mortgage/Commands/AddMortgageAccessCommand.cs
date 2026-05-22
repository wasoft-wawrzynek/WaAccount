using MediatR;
using WaAccount.Mortgage.Database.Repositories;

namespace WaAccount.Mortgage.Commands;

public record AddMortgageAccessCommand(int MortgageId, string TargetUserId) : IRequest;

public class AddMortgageAccessCommandHandler(IMortgageRepository mortgageRepository, IUserRepository userRepository) : IRequestHandler<AddMortgageAccessCommand>
{
    public async Task Handle(AddMortgageAccessCommand command, CancellationToken cancellationToken)
    {
        _ = await mortgageRepository.GetByIdAsync(command.MortgageId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        _ = await userRepository.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new InvalidOperationException($"User {command.TargetUserId} not found.");

        await mortgageRepository.AddUserAccessAsync(command.MortgageId, command.TargetUserId, cancellationToken);
    }
}
