using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record CreateOperationCommand(string UserId, CreateOperationRequest Request) : IRequest<int>;

public class CreateOperationCommandHandler(IUserRepository userRepository, IInvestmentAccountRepository accountRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService, ILogger<CreateOperationCommandHandler> logger) : IRequestHandler<CreateOperationCommand, int>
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
        InvestmentOperationRules.ValidatePayload(
            type,
            command.Request.Amount,
            command.Request.Date,
            command.Request.SourceAccountId,
            command.Request.DestinationAccountId,
            command.Request.InterestYear);

        var accountMap = await LoadRequestedAccounts(command.UserId, command.Request.SourceAccountId, command.Request.DestinationAccountId, cancellationToken);
        var sourceAccount = command.Request.SourceAccountId.HasValue ? accountMap[command.Request.SourceAccountId.Value] : null;
        var destinationAccount = command.Request.DestinationAccountId.HasValue ? accountMap[command.Request.DestinationAccountId.Value] : null;

        EnsureAccountActive(sourceAccount, command.Request.SourceAccountId, "source");
        EnsureAccountActive(destinationAccount, command.Request.DestinationAccountId, "destination");

        InvestmentOperationRules.ValidateAccountKinds(type, sourceAccount, destinationAccount);

        var existingOperations = await operationRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(command.UserId, includeArchived: true, cancellationToken);
        var accountKindsById = allAccounts.ToDictionary(item => item.Id, item => item.Kind);

        var simulatedOperation = new InvestmentOperation
        {
            Id = existingOperations.Count == 0 ? 1 : existingOperations.Max(item => item.Id) + 1,
            UserId = command.UserId,
            SourceAccountId = command.Request.SourceAccountId,
            DestinationAccountId = command.Request.DestinationAccountId,
            Type = type,
            Amount = command.Request.Amount,
            Date = NormalizeDate(command.Request.Date),
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        ledgerService.BuildState(existingOperations.Concat([simulatedOperation]), accountKindsById);

        var operation = new InvestmentOperation
        {
            UserId = command.UserId,
            SourceAccountId = command.Request.SourceAccountId,
            DestinationAccountId = command.Request.DestinationAccountId,
            Type = type,
            Amount = command.Request.Amount,
            Date = NormalizeDate(command.Request.Date),
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes?.Trim(),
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

    private async Task<Dictionary<int, InvestmentAccount>> LoadRequestedAccounts(
        string userId,
        int? sourceAccountId,
        int? destinationAccountId,
        CancellationToken cancellationToken)
    {
        var requestedIds = new HashSet<int>();
        if (sourceAccountId.HasValue)
        {
            requestedIds.Add(sourceAccountId.Value);
        }

        if (destinationAccountId.HasValue)
        {
            requestedIds.Add(destinationAccountId.Value);
        }

        var accounts = await accountRepository.GetByIdsAsync(userId, requestedIds.ToList(), cancellationToken);
        var accountMap = accounts.ToDictionary(item => item.Id);

        if (sourceAccountId.HasValue && !accountMap.ContainsKey(sourceAccountId.Value))
        {
            throw new InvalidOperationException($"Source account {sourceAccountId.Value} not found.");
        }

        if (destinationAccountId.HasValue && !accountMap.ContainsKey(destinationAccountId.Value))
        {
            throw new InvalidOperationException($"Destination account {destinationAccountId.Value} not found.");
        }

        return accountMap;
    }

    private static void EnsureAccountActive(InvestmentAccount? account, int? accountId, string label)
    {
        if (!accountId.HasValue || account is null)
        {
            return;
        }

        if (account.IsArchived)
        {
            throw new InvalidOperationException($"Cannot use archived {label} account {accountId.Value}.");
        }
    }
}
