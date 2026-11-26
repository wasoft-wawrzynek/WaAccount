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

public record CreateTransferCommand(string UserId, TransferOperationRequest Request) : IRequest<int>;

public class CreateTransferCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService,
    ILogger<CreateTransferCommandHandler> logger)
    : IRequestHandler<CreateTransferCommand, int>
{
    private readonly LedgerValidator ledgerValidator = new(ledgerService);

    public async Task<int> Handle(CreateTransferCommand command, CancellationToken cancellationToken)
    {
        var (userId, request) = command;

        // Normalize input
        var operationDate = NormalizeHelper.NormalizeDate(request.Date);
        var operationNotes = NormalizeHelper.NormalizeNotes(request.Notes);

        // Load accounts (the full list is also needed for ledger validation)
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);

        var sourceAccount = allAccounts.Find(item => item.Id == request.SourceAccountId)
            ?? throw new InvalidOperationException($"Source account {request.SourceAccountId} not found.");
        var destinationAccount = allAccounts.Find(item => item.Id == request.DestinationAccountId)
            ?? throw new InvalidOperationException($"Destination account {request.DestinationAccountId} not found.");

        // Validate accounts are active
        if (!sourceAccount.IsActive)
        {
            throw new InvalidOperationException($"Cannot use archived source account {sourceAccount.Id}.");
        }

        if (!destinationAccount.IsActive)
        {
            throw new InvalidOperationException($"Cannot use archived destination account {destinationAccount.Id}.");
        }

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
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        var ledgerSnapshot = ledgerValidator.CreateSnapshot(existingOperations, allAccounts);
        var nextOperationId = GetNextOperationId(ledgerSnapshot);
        var createdAt = DateTime.UtcNow;

        // Simulate operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = nextOperationId,
            UserId = userId,
            Type = DbOperationType.Transfer,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = [.. entries.InternalEntries],
            ExternalOperationEntries = [.. entries.ExternalEntries]
        };

        var valuationUpdates = ledgerValidator.Validate(ledgerSnapshot, simulatedOperation);

        // Create and persist operation
        var operationToSave = new Operation
        {
            UserId = userId,
            Type = DbOperationType.Transfer,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        var savedOperation = await operationRepository.AddAsync(operationToSave, valuationUpdates, cancellationToken);

        logger.LogInformation("Created transfer operation {OperationId} for user {UserId}.", savedOperation.Id, userId);

        return savedOperation.Id;
    }

    private static int GetNextOperationId(LedgerValidator.LedgerSnapshot snapshot) =>
        snapshot.ExistingOperations.Count == 0 ? 1 : snapshot.ExistingOperations.Max(item => item.Id) + 1;
}
