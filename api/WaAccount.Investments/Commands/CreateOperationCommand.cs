using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateOperationCommand(string UserId, CreateOperationRequest Request) : IRequest<int>;

public class CreateOperationCommandHandler(IUserRepository userRepository, ILoanRepository loanRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService, ILogger<CreateOperationCommandHandler> logger) : IRequestHandler<CreateOperationCommand, int>
{
    public async Task<int> Handle(CreateOperationCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            await userRepository.AddAsync(command.UserId, command.UserId, "unknown", cancellationToken);
        }

        var type = InvestmentOperationRules.ParseType(command.Request.Type);
        InvestmentOperationRules.ValidatePayload(type, command.Request.Amount, command.Request.Date, command.Request.LoanId, command.Request.InterestYear);

        if (command.Request.LoanId.HasValue)
        {
            var loan = await loanRepository.GetByIdAsync(command.Request.LoanId.Value, command.UserId, cancellationToken);
            if (loan is null)
            {
                throw new InvalidOperationException($"Loan {command.Request.LoanId.Value} not found.");
            }
        }

        var existingOperations = await operationRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var simulatedOperation = new InvestmentOperation
        {
            Id = existingOperations.Count == 0 ? 1 : existingOperations.Max(item => item.Id) + 1,
            UserId = command.UserId,
            LoanId = command.Request.LoanId,
            Type = type,
            Amount = command.Request.Amount,
            Date = NormalizeDate(command.Request.Date),
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        ledgerService.BuildState(existingOperations.Concat([simulatedOperation]));

        var operation = new InvestmentOperation
        {
            UserId = command.UserId,
            LoanId = command.Request.LoanId,
            Type = type,
            Amount = command.Request.Amount,
            Date = NormalizeDate(command.Request.Date),
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var saved = await operationRepository.AddAsync(operation, cancellationToken);
        logger.LogInformation("Created investment operation {OperationId} ({Type}) for user {UserId}.", saved.Id, saved.Type, command.UserId);

        return saved.Id;
    }

    private static DateTime NormalizeDate(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

        return utc;
    }
}
