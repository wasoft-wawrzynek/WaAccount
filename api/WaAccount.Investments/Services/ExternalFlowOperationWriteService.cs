using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Services;

public sealed class ExternalFlowOperationWriteService(
    OperationWriteInfrastructure writeInfrastructure,
    ILogger<ExternalFlowOperationWriteService> logger)
{
    public async Task<int> CreateAsync(string userId, ExternalFlowOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);
        await writeInfrastructure.EnsureUserExistsAsync(userId, cancellationToken);

        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateExternalFlowPayload(
            request.Amount,
            request.DestinationAmount,
            normalizedDate,
            request.SourceAccountId,
            request.DestinationAccountId);

        var accountMap = await writeInfrastructure.LoadRequestedAccountsAsync(
            userId,
            request.SourceAccountId,
            request.DestinationAccountId,
            cancellationToken);

        var sourceAccount = request.SourceAccountId.HasValue
            ? accountMap[request.SourceAccountId.Value]
            : null;
        var destinationAccount = request.DestinationAccountId.HasValue
            ? accountMap[request.DestinationAccountId.Value]
            : null;

        OperationWriteInfrastructure.EnsureAccountActive(sourceAccount, request.SourceAccountId, "source");
        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");

        OperationRules.ValidateExternalFlowAccountKinds(sourceAccount, destinationAccount, request.DestinationAmount);

        var account = sourceAccount ?? destinationAccount;
        var isMainCurrencyAccount = InvestmentsCurrency.IsMainCurrencyCode(account?.CurrencyCode);
        var resolvedDestinationAmount = isMainCurrencyAccount ? null : request.DestinationAmount;
        var entries = BuildEntries(
            request.SourceAccountId,
            request.DestinationAccountId,
            request.Amount,
            resolvedDestinationAmount);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);
        var simulatedOperationId = writeInfrastructure.GetNextOperationId(snapshot);
        var createdAt = DateTime.UtcNow;
        var simulatedOperation = writeInfrastructure.CreateOperation(
            simulatedOperationId,
            userId,
            DbOperationType.ExternalFlow,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, simulatedOperation);

        var operationToPersist = writeInfrastructure.CreateOperation(
            operationId: null,
            userId,
            DbOperationType.ExternalFlow,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        var savedId = await writeInfrastructure.AddAsync(operationToPersist, cancellationToken);
        logger.LogInformation("Created investment external-flow operation {OperationId} for user {UserId}.", savedId, userId);

        return savedId;
    }

    public async Task UpdateAsync(int operationId, string userId, ExternalFlowOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);

        var currentOperation = await writeInfrastructure.GetRequiredOperationAsync(operationId, userId, cancellationToken);
        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateExternalFlowPayload(
            request.Amount,
            request.DestinationAmount,
            normalizedDate,
            request.SourceAccountId,
            request.DestinationAccountId);

        var accountMap = await writeInfrastructure.LoadRequestedAccountsAsync(
            userId,
            request.SourceAccountId,
            request.DestinationAccountId,
            cancellationToken);

        var sourceAccount = request.SourceAccountId.HasValue
            ? accountMap[request.SourceAccountId.Value]
            : null;
        var destinationAccount = request.DestinationAccountId.HasValue
            ? accountMap[request.DestinationAccountId.Value]
            : null;

        OperationWriteInfrastructure.EnsureAccountActive(sourceAccount, request.SourceAccountId, "source");
        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");

        OperationRules.ValidateExternalFlowAccountKinds(sourceAccount, destinationAccount, request.DestinationAmount);

        var account = sourceAccount ?? destinationAccount;
        var isMainCurrencyAccount = InvestmentsCurrency.IsMainCurrencyCode(account?.CurrencyCode);
        var resolvedDestinationAmount = isMainCurrencyAccount ? null : request.DestinationAmount;
        var entries = BuildEntries(
            request.SourceAccountId,
            request.DestinationAccountId,
            request.Amount,
            resolvedDestinationAmount);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);
        var operation = writeInfrastructure.CreateOperation(
            operationId,
            userId,
            DbOperationType.ExternalFlow,
            normalizedDate,
            normalizedNotes,
            currentOperation.CreatedAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, operation, operationId);
        await writeInfrastructure.UpdateAsync(operation, cancellationToken);

        logger.LogInformation("Updated investment external-flow operation {OperationId} for user {UserId}.", operationId, userId);
    }

    private static OperationEntries BuildEntries(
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
}
