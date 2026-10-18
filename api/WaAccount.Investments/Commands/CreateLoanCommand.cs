using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record CreateLoanCommand(string UserId, string? UserName, string? IdentityProvider, CreateLoanRequest Request) : IRequest<int>;

public class CreateLoanCommandHandler(IUserRepository userRepository, ILoanRepository loanRepository, ILogger<CreateLoanCommandHandler> logger) : IRequestHandler<CreateLoanCommand, int>
{
    public async Task<int> Handle(CreateLoanCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Request.Name))
        {
            throw new InvalidOperationException("Loan name is required.");
        }

        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            await userRepository.AddAsync(
                command.UserId,
                string.IsNullOrWhiteSpace(command.UserName) ? command.UserId : command.UserName,
                string.IsNullOrWhiteSpace(command.IdentityProvider) ? "unknown" : command.IdentityProvider,
                cancellationToken);
        }

        var now = DateTime.UtcNow;
        var loan = new Loan
        {
            UserId = command.UserId,
            Name = command.Request.Name.Trim(),
            Purpose = command.Request.Purpose?.Trim() ?? string.Empty,
            CreatedAt = now,
            UpdatedAt = now
        };

        var saved = await loanRepository.AddAsync(loan, cancellationToken);

        logger.LogInformation("Created investment loan {LoanId} for user {UserId}.", saved.Id, command.UserId);
        return saved.Id;
    }
}
