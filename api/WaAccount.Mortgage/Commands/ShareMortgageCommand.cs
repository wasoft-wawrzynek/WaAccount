using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;

namespace WaAccount.Mortgage.Commands;

public record ShareMortgageCommand(int MortgageId, string CurrentUserId, ShareMortgageRequest Request) : IRequest;

public class ShareMortgageCommandHandler(IMortgageRepository mortgageRepository, IUserRepository userRepository) : IRequestHandler<ShareMortgageCommand>
{
    public async Task Handle(ShareMortgageCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Request.UserId))
        {
            throw new InvalidOperationException("Target user id is required.");
        }

        var mortgage = await mortgageRepository.GetByIdAsync(command.MortgageId, command.CurrentUserId, cancellationToken)
            ?? throw new InvalidOperationException($"Mortgage {command.MortgageId} not found.");

        var targetUser = await userRepository.GetByIdAsync(command.Request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"User {command.Request.UserId} not found.");

        await mortgageRepository.AddUserAccessAsync(mortgage.Id, command.Request.UserId, cancellationToken);
    }
}
