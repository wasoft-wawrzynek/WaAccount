using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Services;

public sealed class IncomeCreditOperationWriteService(
    OperationWriteInfrastructure writeInfrastructure,
    ILogger<IncomeCreditOperationWriteService> logger)
{
    public async Task<int> CreateAsync(string userId, IncomeCreditOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);
        await writeInfrastructure.EnsureUserExistsAsync(userId, cancellationToken);

        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateIncomeCreditPayload(
            request.Amount,
            normalizedDate,
            request.DestinationAccountId);

        var accountMap = await writeInfrastructure.LoadRequestedAccountsAsync(
            userId,
            sourceAccountId: null,
            destinationAccountId: request.DestinationAccountId,
            cancellationToken);

        var destinationAccount = accountMap[request.DestinationAccountId];

        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");
        OperationRules.ValidateIncomeCreditAccountKinds(destinationAccount);

        var entries = new OperationEntries(
            [
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = request.Amount,
                }
            ],
            []);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);
        var simulatedOperationId = writeInfrastructure.GetNextOperationId(snapshot);
        var createdAt = DateTime.UtcNow;
        var simulatedOperation = writeInfrastructure.CreateOperation(
            simulatedOperationId,
            userId,
            DbOperationType.IncomeCredit,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, simulatedOperation);

        var operationToPersist = writeInfrastructure.CreateOperation(
            operationId: null,
            userId,
            DbOperationType.IncomeCredit,
            normalizedDate,
            normalizedNotes,
            createdAt,
            entries);

        var savedId = await writeInfrastructure.AddAsync(operationToPersist, cancellationToken);
        logger.LogInformation("Created investment income-credit operation {OperationId} for user {UserId}.", savedId, userId);

        return savedId;
    }

    public async Task UpdateAsync(int operationId, string userId, IncomeCreditOperationRequest request, CancellationToken cancellationToken)
    {
        OperationWriteInfrastructure.EnsureUserId(userId);

        var currentOperation = await writeInfrastructure.GetRequiredOperationAsync(operationId, userId, cancellationToken);
        var normalizedDate = OperationWriteInfrastructure.NormalizeDate(request.Date);
        var normalizedNotes = OperationWriteInfrastructure.NormalizeNotes(request.Notes);

        OperationRules.ValidateIncomeCreditPayload(
            request.Amount,
            normalizedDate,
            request.DestinationAccountId);

        var accountMap = await writeInfrastructure.LoadRequestedAccountsAsync(
            userId,
            sourceAccountId: null,
            destinationAccountId: request.DestinationAccountId,
            cancellationToken);

        var destinationAccount = accountMap[request.DestinationAccountId];

        OperationWriteInfrastructure.EnsureAccountActive(destinationAccount, request.DestinationAccountId, "destination");
        OperationRules.ValidateIncomeCreditAccountKinds(destinationAccount);

        var entries = new OperationEntries(
            [
                new InternalOperationEntry
                {
                    AccountId = request.DestinationAccountId,
                    Amount = request.Amount,
                }
            ],
            []);

        var snapshot = await writeInfrastructure.LoadLedgerSnapshotAsync(userId, cancellationToken);
        var operation = writeInfrastructure.CreateOperation(
            operationId,
            userId,
            DbOperationType.IncomeCredit,
            normalizedDate,
            normalizedNotes,
            currentOperation.CreatedAt,
            entries);

        writeInfrastructure.ValidateLedgerCanApply(snapshot, operation, operationId);
        await writeInfrastructure.UpdateAsync(operation, cancellationToken);

        logger.LogInformation("Updated investment income-credit operation {OperationId} for user {UserId}.", operationId, userId);
    }
}
