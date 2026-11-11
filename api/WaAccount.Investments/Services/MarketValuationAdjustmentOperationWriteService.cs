using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Services;

public sealed class MarketValuationAdjustmentOperationWriteService(
    OperationWriteInfrastructure writeInfrastructure,
    ILogger<MarketValuationAdjustmentOperationWriteService> logger)
{
    public async Task<int> CreateAsync(string userId, MarketValuationAdjustmentOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);
        await writeInfrastructure.EnsureUserExistsAsync(userId, cancellationToken);

        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateMarketValuationAdjustmentPayload(
            request.CurrentAccountValue,
            normalizedDate,
            request.DestinationAccountId);

        var accountMap = await writeInfrastructure.LoadRequestedAccountsAsync(
            userId,
            sourceAccountId: null,
            destinationAccountId: request.DestinationAccountId,
            cancellationToken);

        var destinationAccount = accountMap[request.DestinationAccountId];

        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");
        OperationRules.ValidateMarketValuationAdjustmentAccountKinds(destinationAccount);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);
        var simulatedOperationId = writeInfrastructure.GetNextOperationId(snapshot);

        var currentBalance = writeInfrastructure.CalculateAccountBalanceBefore(
            snapshot,
            normalizedDate,
            simulatedOperationId,
            request.DestinationAccountId);
        var delta = request.CurrentAccountValue - currentBalance;
        if (delta == 0)
        {
            throw new InvalidOperationException("Current account value matches the existing balance. No market valuation update is needed.");
        }

        var entries = new OperationEntries(
            [
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = delta,
                }
            ],
            []);

        var createdAt = DateTime.UtcNow;
        var simulatedOperation = writeInfrastructure.CreateOperation(
            simulatedOperationId,
            userId,
            DbOperationType.MarketValuationAdjustment,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, simulatedOperation);

        var operationToPersist = writeInfrastructure.CreateOperation(
            operationId: null,
            userId,
            DbOperationType.MarketValuationAdjustment,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        var savedId = await writeInfrastructure.AddAsync(operationToPersist, cancellationToken);
        logger.LogInformation("Created investment market-valuation-adjustment operation {OperationId} for user {UserId}.", savedId, userId);

        return savedId;
    }

    public async Task UpdateAsync(int operationId, string userId, MarketValuationAdjustmentOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);

        var currentOperation = await writeInfrastructure.GetRequiredOperationAsync(operationId, userId, cancellationToken);
        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateMarketValuationAdjustmentPayload(
            request.CurrentAccountValue,
            normalizedDate,
            request.DestinationAccountId);

        var accountMap = await writeInfrastructure.LoadRequestedAccountsAsync(
            userId,
            sourceAccountId: null,
            destinationAccountId: request.DestinationAccountId,
            cancellationToken);

        var destinationAccount = accountMap[request.DestinationAccountId];

        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");
        OperationRules.ValidateMarketValuationAdjustmentAccountKinds(destinationAccount);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);

        var currentBalance = writeInfrastructure.CalculateAccountBalanceBefore(
            snapshot,
            normalizedDate,
            operationId,
            request.DestinationAccountId,
            excludedOperationId: operationId);
        var delta = request.CurrentAccountValue - currentBalance;
        if (delta == 0)
        {
            throw new InvalidOperationException("Current account value matches the existing balance. No market valuation update is needed.");
        }

        var entries = new OperationEntries(
            [
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = delta,
                }
            ],
            []);

        var operation = writeInfrastructure.CreateOperation(
            operationId,
            userId,
            DbOperationType.MarketValuationAdjustment,
            normalizedDate,
            normalizedNotes,
            currentOperation.CreatedAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, operation, operationId);
        await writeInfrastructure.UpdateAsync(operation, cancellationToken);

        logger.LogInformation("Updated investment market-valuation-adjustment operation {OperationId} for user {UserId}.", operationId, userId);
    }
}
