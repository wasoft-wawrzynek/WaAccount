using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record UpdateOperationCommand(int OperationId, string UserId, UpdateOperationRequest Request) : IRequest;

public class UpdateOperationCommandHandler(IInvestmentAccountRepository accountRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService, ILogger<UpdateOperationCommandHandler> logger) : IRequestHandler<UpdateOperationCommand>
{
    public async Task Handle(UpdateOperationCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var currentOperation = await operationRepository.GetByIdAsync(command.OperationId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {command.OperationId} not found.");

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
            Id = command.OperationId,
            UserId = command.UserId,
            SourceAccountId = command.Request.SourceAccountId,
            DestinationAccountId = command.Request.DestinationAccountId,
            Type = type,
            Amount = command.Request.Amount,
            Date = NormalizeDate(command.Request.Date),
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes?.Trim(),
            CreatedAt = currentOperation.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        var simulatedOperations = existingOperations
            .Where(item => item.Id != command.OperationId)
            .Concat([simulatedOperation])
            .ToList();

        ledgerService.BuildState(simulatedOperations, accountKindsById);

        currentOperation.Type = type;
        currentOperation.Amount = command.Request.Amount;
        currentOperation.Date = NormalizeDate(command.Request.Date);
        currentOperation.SourceAccountId = command.Request.SourceAccountId;
        currentOperation.DestinationAccountId = command.Request.DestinationAccountId;
        currentOperation.InterestYear = command.Request.InterestYear;
        currentOperation.Notes = command.Request.Notes?.Trim();
        currentOperation.UpdatedAt = DateTime.UtcNow;

        await operationRepository.UpdateAsync(currentOperation, cancellationToken);
        logger.LogInformation("Updated investment operation {OperationId} for user {UserId}.", command.OperationId, command.UserId);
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
