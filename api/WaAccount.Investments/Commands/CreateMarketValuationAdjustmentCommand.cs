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

public record CreateMarketValuationAdjustmentCommand(string UserId, MarketValuationAdjustmentOperationRequest Request) : IRequest<int>;

public class CreateMarketValuationAdjustmentCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService,
    ILogger<CreateMarketValuationAdjustmentCommandHandler> logger)
    : IRequestHandler<CreateMarketValuationAdjustmentCommand, int>
{
    private readonly AccountLoader accountLoader = new(accountRepository);
    private readonly LedgerValidator ledgerValidator = new(ledgerService);

    public async Task<int> Handle(CreateMarketValuationAdjustmentCommand command, CancellationToken cancellationToken)
    {
        var (userId, request) = command;

        // Normalize input
        var operationDate = NormalizeHelper.NormalizeDate(request.Date);
        var operationNotes = NormalizeHelper.NormalizeNotes(request.Notes);

        // Load account
        var accountMap = await accountLoader.LoadAsync(userId, null, request.DestinationAccountId, cancellationToken);
        var destinationAccount = accountMap[request.DestinationAccountId];

        // Validate account is active
        accountLoader.EnsureActive(destinationAccount, request.DestinationAccountId, "destination");

        // Validate account kind
        AccountValidationHelper.ValidateMarketValuationAdjustmentAccount(destinationAccount);

        // Load and validate ledger
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        var ledgerSnapshot = ledgerValidator.CreateSnapshot(existingOperations, allAccounts);
        var nextOperationId = GetNextOperationId(ledgerSnapshot);
        var createdAt = DateTime.UtcNow;

        // Calculate delta between requested value and current balance before this operation
        var currentBalance = ledgerValidator.CalculateAccountBalanceBefore(
            ledgerSnapshot,
            operationDate,
            nextOperationId,
            request.DestinationAccountId);

        var delta = request.CurrentAccountValue - currentBalance;
        if (delta == 0)
        {
            throw new InvalidOperationException("Current account value matches the existing balance. No market valuation update is needed.");
        }

        // Build operation entries with calculated delta
        var entries = (
            InternalEntries: new List<InternalOperationEntry>
            {
                new()
                {
                    AccountId = request.DestinationAccountId,
                    Amount = delta,
                }
            },
            ExternalEntries: new List<ExternalOperationEntry>()
        );

        // Simulate operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = nextOperationId,
            UserId = userId,
            Type = DbOperationType.MarketValuationAdjustment,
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
            Type = DbOperationType.MarketValuationAdjustment,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        var savedOperation = await operationRepository.AddAsync(operationToSave, valuationUpdates, cancellationToken);

        logger.LogInformation("Created market-valuation-adjustment operation {OperationId} for user {UserId}.", savedOperation.Id, userId);

        return savedOperation.Id;
    }

    private static int GetNextOperationId(LedgerValidator.LedgerSnapshot snapshot) =>
        snapshot.ExistingOperations.Count == 0 ? 1 : snapshot.ExistingOperations.Max(item => item.Id) + 1;
}
