using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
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

        var type = command.Request.Type.ToDomain();
        var normalizedDate = NormalizeDate(command.Request.Date);
        InvestmentOperationRules.ValidatePayload(new OperationPayload(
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

        InvestmentOperationRules.ValidateAccountKinds(type, sourceAccount, destinationAccount, command.Request.DestinationAmount);

        var existingOperations = await operationRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(command.UserId, includeArchived: true, cancellationToken);
        var accountKindsById = allAccounts.ToDictionary(item => item.Id, item => item.Kind);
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

        var simulatedOperation = new InvestmentOperation
        {
            Id = command.OperationId,
            UserId = command.UserId,
            SourceAccountId = command.Request.SourceAccountId,
            DestinationAccountId = command.Request.DestinationAccountId,
            Type = type,
            Amount = resolvedAmounts.Amount,
            DestinationAmount = resolvedAmounts.DestinationAmount,
            Date = normalizedDate,
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes?.Trim(),
            CreatedAt = currentOperation.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        var simulatedOperations = existingOperations
            .Where(item => item.Id != command.OperationId)
            .Concat([simulatedOperation])
            .ToList();

        ledgerService.BuildState(simulatedOperations, accountKindsById, accountCurrenciesById);

        currentOperation.Type = type;
        currentOperation.Amount = resolvedAmounts.Amount;
        currentOperation.DestinationAmount = resolvedAmounts.DestinationAmount;
        currentOperation.Date = normalizedDate;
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

    private (decimal Amount, decimal? DestinationAmount) ResolveAmounts(OperationResolutionContext context)
    {
        return context.Type switch
        {
            InvestmentOperationType.Deposit => ResolveDepositAmounts(context),
            InvestmentOperationType.Transfer => ResolveTransferAmounts(context),
            InvestmentOperationType.MarketValuationAdjustment => ResolveMarketValuationAmounts(context),
            _ => (context.Request.Amount, null),
        };
    }

    private static (decimal Amount, decimal? DestinationAmount) ResolveDepositAmounts(OperationResolutionContext context)
    {
        var isMainCurrencyDestination = InvestmentsCurrency.IsMainCurrencyCode(context.DestinationAccount?.CurrencyCode);
        return (context.Request.Amount, isMainCurrencyDestination ? null : context.Request.DestinationAmount);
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

    private sealed record OperationResolutionContext(
        InvestmentOperationType Type,
        UpdateOperationRequest Request,
        InvestmentAccount? SourceAccount,
        InvestmentAccount? DestinationAccount,
        DateTime NormalizedDate,
        int OperationId,
        IReadOnlyCollection<InvestmentOperation> ExistingOperations,
        IReadOnlyDictionary<int, InvestmentAccountKind> AccountKindsById,
        int? ExcludedOperationId);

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
