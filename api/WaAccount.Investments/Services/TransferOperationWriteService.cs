using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Services;

public sealed class TransferOperationWriteService(
    OperationWriteInfrastructure writeInfrastructure,
    ILogger<TransferOperationWriteService> logger)
{
    public async Task<int> CreateAsync(string userId, TransferOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);
        await writeInfrastructure.EnsureUserExistsAsync(userId, cancellationToken);

        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateTransferPayload(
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

        var sourceAccount = accountMap[request.SourceAccountId];
        var destinationAccount = accountMap[request.DestinationAccountId];

        OperationWriteInfrastructure.EnsureAccountActive(sourceAccount, request.SourceAccountId, "source");
        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");

        OperationRules.ValidateTransferAccountKinds(sourceAccount, destinationAccount, request.DestinationAmount);

        var sameCurrency = InvestmentsCurrency.HaveSameCurrencyCodes(
            sourceAccount.CurrencyCode,
            destinationAccount.CurrencyCode);
        var resolvedDestinationAmount = sameCurrency ? null : request.DestinationAmount;

        var entries = new OperationEntries(
            [
                new InternalOperationEntry
                {
                    AccountId = request.SourceAccountId,
                    Amount = -request.Amount,
                },
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = resolvedDestinationAmount ?? request.Amount,
                }
            ],
            []);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);
        var simulatedOperationId = writeInfrastructure.GetNextOperationId(snapshot);
        var createdAt = DateTime.UtcNow;
        var simulatedOperation = writeInfrastructure.CreateOperation(
            simulatedOperationId,
            userId,
            DbOperationType.Transfer,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, simulatedOperation);

        var operationToPersist = writeInfrastructure.CreateOperation(
            operationId: null,
            userId,
            DbOperationType.Transfer,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        var savedId = await writeInfrastructure.AddAsync(operationToPersist, cancellationToken);
        logger.LogInformation("Created investment transfer operation {OperationId} for user {UserId}.", savedId, userId);

        return savedId;
    }

    public async Task UpdateAsync(int operationId, string userId, TransferOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);

        var currentOperation = await writeInfrastructure.GetRequiredOperationAsync(operationId, userId, cancellationToken);
        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateTransferPayload(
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

        var sourceAccount = accountMap[request.SourceAccountId];
        var destinationAccount = accountMap[request.DestinationAccountId];

        OperationWriteInfrastructure.EnsureAccountActive(sourceAccount, request.SourceAccountId, "source");
        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");

        OperationRules.ValidateTransferAccountKinds(sourceAccount, destinationAccount, request.DestinationAmount);

        var sameCurrency = InvestmentsCurrency.HaveSameCurrencyCodes(
            sourceAccount.CurrencyCode,
            destinationAccount.CurrencyCode);
        var resolvedDestinationAmount = sameCurrency ? null : request.DestinationAmount;

        var entries = new OperationEntries(
            [
                new InternalOperationEntry
                {
                    AccountId = request.SourceAccountId,
                    Amount = -request.Amount,
                },
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = resolvedDestinationAmount ?? request.Amount,
                }
            ],
            []);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);
        var operation = writeInfrastructure.CreateOperation(
            operationId,
            userId,
            DbOperationType.Transfer,
            normalizedDate,
            normalizedNotes,
            currentOperation.CreatedAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, operation, operationId);
        await writeInfrastructure.UpdateAsync(operation, cancellationToken);

        logger.LogInformation("Updated investment transfer operation {OperationId} for user {UserId}.", operationId, userId);
    }
}
