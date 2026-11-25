using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Helpers;
using WaAccount.Investments.Services;
using WaAccount.Investments.Services.Obsolete;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Commands;

public record UpdateTransferCommand(int OperationId, string UserId, TransferOperationRequest Request) : IRequest;

public class UpdateTransferCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService,
    ILogger<UpdateTransferCommandHandler> logger)
    : IRequestHandler<UpdateTransferCommand>
{
    private readonly AccountLoader accountLoader = new(accountRepository);
    private readonly LedgerValidator ledgerValidator = new(ledgerService);

    public async Task Handle(UpdateTransferCommand command, CancellationToken cancellationToken)
    {
        var (operationId, userId, request) = command;

        // Get existing operation
        var existingOperation = await operationRepository.GetByIdAsync(operationId, userId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {operationId} not found.");

        OperationTypeGuard.EnsureType(existingOperation, DbOperationType.Transfer);

        // Normalize input
        var operationDate = NormalizeHelper.NormalizeDate(request.Date);
        var operationNotes = NormalizeHelper.NormalizeNotes(request.Notes);

        // Load accounts
        var accountMap = await accountLoader.LoadAsync(
            userId,
            request.SourceAccountId,
            request.DestinationAccountId,
            cancellationToken);

        var sourceAccount = accountMap[request.SourceAccountId];
        var destinationAccount = accountMap[request.DestinationAccountId];

        // Validate accounts are active
        accountLoader.EnsureActive(sourceAccount, request.SourceAccountId, "source");
        accountLoader.EnsureActive(destinationAccount, request.DestinationAccountId, "destination");

        // Validate account kinds
        AccountValidationHelper.ValidateTransferAccounts(sourceAccount, destinationAccount, request.DestinationAmount);

        // Resolve destination amount based on currency match
        var sameCurrency = InvestmentsCurrency.HaveSameCurrencyCodes(
            sourceAccount.CurrencyCode,
            destinationAccount.CurrencyCode);
        var resolvedDestinationAmount = sameCurrency ? null : request.DestinationAmount;

        // Build operation entries
        var entries = (
            InternalEntries: new List<InternalOperationEntry>
            {
                new()
                {
                    AccountId = request.SourceAccountId,
                    Amount = -request.Amount,
                },
                new()
                {
                    AccountId = request.DestinationAccountId,
                    Amount = resolvedDestinationAmount ?? request.Amount,
                }
            },
            ExternalEntries: new List<ExternalOperationEntry>()
        );

        // Load and validate ledger
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        var ledgerSnapshot = ledgerValidator.CreateSnapshot(existingOperations, allAccounts);

        // Simulate updated operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = operationId,
            UserId = userId,
            Type = DbOperationType.Transfer,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = existingOperation.CreatedAt,
            InternalOperationEntries = [.. entries.InternalEntries],
            ExternalOperationEntries = [.. entries.ExternalEntries]
        };

        var valuationUpdates = ledgerValidator.Validate(ledgerSnapshot, simulatedOperation, excludedOperationId: operationId);

        // Update operation
        var operationToUpdate = new Operation
        {
            Id = operationId,
            UserId = userId,
            Type = DbOperationType.Transfer,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = existingOperation.CreatedAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        await operationRepository.UpdateAsync(operationToUpdate, valuationUpdates, cancellationToken);

        logger.LogInformation("Updated transfer operation {OperationId} for user {UserId}.", operationId, userId);
    }
}
