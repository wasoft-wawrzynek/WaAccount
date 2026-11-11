using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Commands;

public record UpdateOperationCommand(int OperationId, string UserId, UpdateOperationRequest Request) : IRequest;

public class UpdateOperationCommandHandler(IAccountRepository accountRepository, IOperationRepository operationRepository, IInvestmentsLedgerService ledgerService, ILogger<UpdateOperationCommandHandler> logger) : IRequestHandler<UpdateOperationCommand>
{
    public async Task Handle(UpdateOperationCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var currentOperation = await operationRepository.GetByIdAsync(command.OperationId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {command.OperationId} not found.");

        var type = command.Request.Type.ToDomain();
        var normalizedDate = NormalizeDate(command.Request.Date);

        OperationRules.ValidatePayload(new OperationPayload(
            Type: type,
            Amount: command.Request.Amount,
            DestinationAmount: command.Request.DestinationAmount,
            CurrentAccountValue: command.Request.CurrentAccountValue,
            Date: normalizedDate,
            SourceAccountId: command.Request.SourceAccountId,
            DestinationAccountId: command.Request.DestinationAccountId,
            InterestYear: command.Request.InterestYear));

        var accountMap = await LoadRequestedAccounts(command.UserId, command.Request.SourceAccountId, command.Request.DestinationAccountId, cancellationToken);
        var sourceAccount = command.Request.SourceAccountId.HasValue ? accountMap[command.Request.SourceAccountId.Value] : null;
        var destinationAccount = command.Request.DestinationAccountId.HasValue ? accountMap[command.Request.DestinationAccountId.Value] : null;

        EnsureAccountActive(sourceAccount, command.Request.SourceAccountId, "source");
        EnsureAccountActive(destinationAccount, command.Request.DestinationAccountId, "destination");

        OperationRules.ValidateAccountKinds(type, sourceAccount, destinationAccount, command.Request.DestinationAmount);

        var existingOperations = await operationRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(command.UserId, includeInactive: true, cancellationToken);
        var accountKindsById = allAccounts.ToDictionary(item => item.Id, item => item.AccountType);
        var accountCurrenciesById = allAccounts.ToDictionary(item => item.Id, item => item.CurrencyCode);

        var resolutionContext = new OperationResolutionContext(
            Type: type,
            Request: command.Request,
            SourceAccount: sourceAccount,
            DestinationAccount: destinationAccount,
            NormalizedDate: normalizedDate,
            OperationId: command.OperationId,
            ExistingOperations: existingOperations,
            AccountKindsById: accountKindsById,
            ExcludedOperationId: command.OperationId);
        var resolvedAmounts = ResolveAmounts(resolutionContext);

        var entries = BuildEntries(
            type,
            command.Request.SourceAccountId,
            command.Request.DestinationAccountId,
            resolvedAmounts.Amount,
            resolvedAmounts.DestinationAmount);

        var simulatedOperation = new Operation
        {
            Id = command.OperationId,
            UserId = command.UserId,
            Type = type,
            Date = normalizedDate,
            Description = command.Request.Notes?.Trim(),
            CreatedAt = currentOperation.CreatedAt,
            InternalOperationEntries = entries.InternalEntries
                .Select(item => new InternalOperationEntry
                {
                    AccountId = item.AccountId,
                    Amount = item.Amount,
                })
                .ToList(),
            ExternalOperationEntries = entries.ExternalEntries
                .Select(item => new ExternalOperationEntry
                {
                    Amount = item.Amount,
                    CurrencyCode = item.CurrencyCode,
                })
                .ToList()
        };

        var simulatedOperations = existingOperations
            .Where(item => item.Id != command.OperationId)
            .Concat([simulatedOperation])
            .ToList();

        ledgerService.BuildState(simulatedOperations, accountKindsById, accountCurrenciesById);

        var updatedOperation = new Operation
        {
            Id = command.OperationId,
            UserId = command.UserId,
            Type = type,
            Date = normalizedDate,
            Description = command.Request.Notes?.Trim(),
            CreatedAt = currentOperation.CreatedAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries,
        };

        await operationRepository.UpdateAsync(updatedOperation, cancellationToken);
        logger.LogInformation("Updated investment operation {OperationId} for user {UserId}.", command.OperationId, command.UserId);
    }

    private static DateTime NormalizeDate(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

        return utc;
    }

    private (decimal Amount, decimal? DestinationAmount) ResolveAmounts(OperationResolutionContext context)
    {
        return context.Type switch
        {
            DbOperationType.ExternalFlow => ResolveExternalFlowAmounts(context),
            DbOperationType.Transfer => ResolveTransferAmounts(context),
            DbOperationType.MarketValuationAdjustment => ResolveMarketValuationAmounts(context),
            _ => (context.Request.Amount, null),
        };
    }

    private static (decimal Amount, decimal? DestinationAmount) ResolveExternalFlowAmounts(OperationResolutionContext context)
    {
        var account = context.SourceAccount ?? context.DestinationAccount;
        var isMainCurrencyAccount = InvestmentsCurrency.IsMainCurrencyCode(account?.CurrencyCode);
        return (context.Request.Amount, isMainCurrencyAccount ? null : context.Request.DestinationAmount);
    }

    private static (decimal Amount, decimal? DestinationAmount) ResolveTransferAmounts(OperationResolutionContext context)
    {
        var sameCurrency = InvestmentsCurrency.HaveSameCurrencyCodes(
            context.SourceAccount?.CurrencyCode,
            context.DestinationAccount?.CurrencyCode);

        return (context.Request.Amount, sameCurrency ? null : context.Request.DestinationAmount);
    }

    private (decimal Amount, decimal? DestinationAmount) ResolveMarketValuationAmounts(OperationResolutionContext context)
    {
        if (!context.Request.DestinationAccountId.HasValue)
        {
            throw new InvalidOperationException("Destination account is required for market valuation operations.");
        }

        if (!context.Request.CurrentAccountValue.HasValue)
        {
            throw new InvalidOperationException("CurrentAccountValue is required for market valuation operations.");
        }

        var currentBalance = CalculateAccountBalanceBefore(context, context.Request.DestinationAccountId.Value);
        var delta = context.Request.CurrentAccountValue.Value - currentBalance;
        if (delta == 0)
        {
            throw new InvalidOperationException("Current account value matches the existing balance. No market valuation update is needed.");
        }

        return (delta, null);
    }

    private decimal CalculateAccountBalanceBefore(OperationResolutionContext context, int accountId)
    {
        var priorOperations = context.ExistingOperations
            .Where(item =>
                (!context.ExcludedOperationId.HasValue || item.Id != context.ExcludedOperationId.Value) &&
                (item.Date < context.NormalizedDate || (item.Date == context.NormalizedDate && item.Id < context.OperationId)))
            .ToList();

        var priorState = ledgerService.BuildState(priorOperations, context.AccountKindsById);
        return priorState.AccountBalances.TryGetValue(accountId, out var value) ? value : 0m;
    }

    private static OperationEntries BuildEntries(
        DbOperationType type,
        int? sourceAccountId,
        int? destinationAccountId,
        decimal amount,
        decimal? destinationAmount)
    {
        return type switch
        {
            DbOperationType.ExternalFlow => BuildExternalFlowEntries(sourceAccountId, destinationAccountId, amount, destinationAmount),
            DbOperationType.Transfer => BuildTransferEntries(sourceAccountId, destinationAccountId, amount, destinationAmount),
            DbOperationType.LoanInterestAccrual =>
                new OperationEntries(
                    [
                        new InternalOperationEntry
                        {
                            AccountId = destinationAccountId ?? throw new InvalidOperationException("Destination account is required for loan interest accrual operations."),
                            Amount = amount,
                        }
                    ],
                    []),
            DbOperationType.IncomeCredit =>
                new OperationEntries(
                    [
                        new InternalOperationEntry
                        {
                            AccountId = destinationAccountId ?? throw new InvalidOperationException("Destination account is required for income credit operations."),
                            Amount = amount,
                        }
                    ],
                    []),
            DbOperationType.MarketValuationAdjustment =>
                new OperationEntries(
                    [
                        new InternalOperationEntry
                        {
                            AccountId = destinationAccountId ?? throw new InvalidOperationException("Destination account is required for market valuation operations."),
                            Amount = amount,
                        }
                    ],
                    []),
            _ => throw new InvalidOperationException($"Unsupported operation type '{type}'.")
        };
    }

    private static OperationEntries BuildExternalFlowEntries(
        int? sourceAccountId,
        int? destinationAccountId,
        decimal amount,
        decimal? destinationAmount)
    {
        if (destinationAccountId.HasValue)
        {
            return new OperationEntries(
                [
                    new InternalOperationEntry
                    {
                        AccountId = destinationAccountId.Value,
                        Amount = destinationAmount ?? amount,
                    }
                ],
                [
                    new ExternalOperationEntry
                    {
                        Amount = amount,
                        CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
                    }
                ]);
        }

        if (sourceAccountId.HasValue)
        {
            return new OperationEntries(
                [
                    new InternalOperationEntry
                    {
                        AccountId = sourceAccountId.Value,
                        Amount = -(destinationAmount ?? amount),
                    }
                ],
                [
                    new ExternalOperationEntry
                    {
                        Amount = -amount,
                        CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
                    }
                ]);
        }

        throw new InvalidOperationException("External flow requires source or destination account.");
    }

    private static OperationEntries BuildTransferEntries(int? sourceAccountId, int? destinationAccountId, decimal amount, decimal? destinationAmount)
    {
        var sourceId = sourceAccountId ?? throw new InvalidOperationException("Source account is required.");
        var destinationId = destinationAccountId ?? throw new InvalidOperationException("Destination account is required.");

        return new OperationEntries(
            [
                new InternalOperationEntry
                {
                    AccountId = sourceId,
                    Amount = -amount,
                },
                new InternalOperationEntry
                {
                    AccountId = destinationId,
                    Amount = destinationAmount ?? amount,
                }
            ],
            []);
    }

    private sealed record OperationEntries(
        List<InternalOperationEntry> InternalEntries,
        List<ExternalOperationEntry> ExternalEntries);

    private sealed record OperationResolutionContext(
        DbOperationType Type,
        UpdateOperationRequest Request,
        Account? SourceAccount,
        Account? DestinationAccount,
        DateTime NormalizedDate,
        int OperationId,
        IReadOnlyCollection<Operation> ExistingOperations,
        IReadOnlyDictionary<int, AccountType> AccountKindsById,
        int? ExcludedOperationId);

    private async Task<Dictionary<int, Account>> LoadRequestedAccounts(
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

    private static void EnsureAccountActive(Account? account, int? accountId, string label)
    {
        if (!accountId.HasValue || account is null)
        {
            return;
        }

        if (!account.IsActive)
        {
            throw new InvalidOperationException($"Cannot use archived {label} account {accountId.Value}.");
        }
    }
}
