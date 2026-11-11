using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateLoanCommand(string UserId, string? UserName, string? IdentityProvider, CreateLoanRequest Request) : IRequest<int>;

public class CreateLoanCommandHandler(IUserRepository userRepository, IAccountRepository accountRepository, ILoanRepository loanRepository, ILogger<CreateLoanCommandHandler> logger) : IRequestHandler<CreateLoanCommand, int>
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
        var loanAccount = new Account
        {
            UserId = command.UserId,
            Name = AccountRules.NormalizeName(command.Request.Name),
            Description = AccountRules.NormalizePurpose(command.Request.Purpose),
            CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
            AccountType = AccountType.Loan,
            Liquidity = Liquidity.Delayed,
            IsActive = true,
            CreatedAt = now
        };

        var savedAccount = await accountRepository.AddAsync(loanAccount, cancellationToken);

        var loan = new Loan
        {
            Name = savedAccount.Name,
            CurrencyCode = savedAccount.CurrencyCode,
            AccountId = savedAccount.Id,
            StartDate = now,
            Description = savedAccount.Description,
        };

        var savedLoan = await loanRepository.AddAsync(loan, cancellationToken);

        logger.LogInformation("Created loan {LoanId} with account {AccountId} for user {UserId}.", savedLoan.Id, savedAccount.Id, command.UserId);
        return savedLoan.Id;
    }
}
