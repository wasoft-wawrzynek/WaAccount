using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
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

        var type = command.Request.Type.ToDomain();
        var normalizedDate = NormalizeDate(command.Request.Date);
        InvestmentOperationRules.ValidatePayload(
            type,
            command.Request.Amount,
            command.Request.DestinationAmount,
            command.Request.CurrentAccountValue,
            normalizedDate,
            command.Request.SourceAccountId,
            command.Request.DestinationAccountId,
            command.Request.InterestYear);

        var accountMap = await LoadRequestedAccounts(command.UserId, command.Request.SourceAccountId, command.Request.DestinationAccountId, cancellationToken);
        var sourceAccount = command.Request.SourceAccountId.HasValue ? accountMap[command.Request.SourceAccountId.Value] : null;
        var destinationAccount = command.Request.DestinationAccountId.HasValue ? accountMap[command.Request.DestinationAccountId.Value] : null;

        EnsureAccountActive(sourceAccount, command.Request.SourceAccountId, "source");
        EnsureAccountActive(destinationAccount, command.Request.DestinationAccountId, "destination");

        InvestmentOperationRules.ValidateAccountKinds(type, sourceAccount, destinationAccount, command.Request.DestinationAmount);

        var existingOperations = await operationRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(command.UserId, includeArchived: true, cancellationToken);
        var accountKindsById = allAccounts.ToDictionary(item => item.Id, item => item.Kind);
        var accountCurrenciesById = allAccounts.ToDictionary(item => item.Id, item => item.CurrencyCode);
        var simulatedOperationId = existingOperations.Count == 0 ? 1 : existingOperations.Max(item => item.Id) + 1;

        var resolvedAmounts = ResolveAmounts(
            type,
            command.Request.Amount,
            command.Request.DestinationAmount,
            command.Request.CurrentAccountValue,
            command.Request.SourceAccountId,
            command.Request.DestinationAccountId,
            sourceAccount,
            destinationAccount,
            normalizedDate,
            simulatedOperationId,
            existingOperations,
            accountKindsById);

        var simulatedOperation = new InvestmentOperation
        {
            Id = simulatedOperationId,
            UserId = command.UserId,
            SourceAccountId = command.Request.SourceAccountId,
            DestinationAccountId = command.Request.DestinationAccountId,
            Type = type,
            Amount = resolvedAmounts.Amount,
            DestinationAmount = resolvedAmounts.DestinationAmount,
            Date = normalizedDate,
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        ledgerService.BuildState(existingOperations.Concat([simulatedOperation]), accountKindsById, accountCurrenciesById);

        var operation = new InvestmentOperation
        {
            UserId = command.UserId,
            SourceAccountId = command.Request.SourceAccountId,
            DestinationAccountId = command.Request.DestinationAccountId,
            Type = type,
            Amount = resolvedAmounts.Amount,
            DestinationAmount = resolvedAmounts.DestinationAmount,
            Date = normalizedDate,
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

    private (decimal Amount, decimal? DestinationAmount) ResolveAmounts(
        InvestmentOperationType type,
        decimal requestAmount,
        decimal? requestDestinationAmount,
        decimal? currentAccountValue,
        int? sourceAccountId,
        int? destinationAccountId,
        InvestmentAccount? sourceAccount,
        InvestmentAccount? destinationAccount,
        DateTime normalizedDate,
        int operationId,
        IReadOnlyCollection<InvestmentOperation> existingOperations,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById)
    {
        switch (type)
        {
            case InvestmentOperationType.Transfer:
            {
                var sourceCurrency = sourceAccount?.CurrencyCode?.Trim();
                var destinationCurrency = destinationAccount?.CurrencyCode?.Trim();
                var sameCurrency = string.Equals(sourceCurrency, destinationCurrency, StringComparison.OrdinalIgnoreCase);
                return (requestAmount, sameCurrency ? null : requestDestinationAmount);
            }
            case InvestmentOperationType.MarketValuationAdjustment:
            {
                if (!destinationAccountId.HasValue)
                {
                    throw new InvalidOperationException("Destination account is required for market valuation operations.");
                }

                if (!currentAccountValue.HasValue)
                {
                    throw new InvalidOperationException("CurrentAccountValue is required for market valuation operations.");
                }

                var currentBalance = CalculateAccountBalanceBefore(
                    destinationAccountId.Value,
                    normalizedDate,
                    operationId,
                    existingOperations,
                    accountKindsById,
                    excludedOperationId: null);

                var delta = currentAccountValue.Value - currentBalance;
                if (delta == 0)
                {
                    throw new InvalidOperationException("Current account value matches the existing balance. No market valuation update is needed.");
                }

                return (delta, null);
            }
            default:
                return (requestAmount, null);
        }
    }

    private decimal CalculateAccountBalanceBefore(
        int accountId,
        DateTime operationDate,
        int operationId,
        IReadOnlyCollection<InvestmentOperation> existingOperations,
        IReadOnlyDictionary<int, InvestmentAccountKind> accountKindsById,
        int? excludedOperationId)
    {
        var priorOperations = existingOperations
            .Where(item =>
                (!excludedOperationId.HasValue || item.Id != excludedOperationId.Value) &&
                (item.Date < operationDate || (item.Date == operationDate && item.Id < operationId)))
            .ToList();

        var priorState = ledgerService.BuildState(priorOperations, accountKindsById);
        return priorState.AccountBalances.TryGetValue(accountId, out var value) ? value : 0m;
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
