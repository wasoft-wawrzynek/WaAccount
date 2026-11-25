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

public record CreateLoanInterestAccrualCommand(string UserId, LoanInterestAccrualOperationRequest Request) : IRequest<int>;

public class CreateLoanInterestAccrualCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService,
    ILogger<CreateLoanInterestAccrualCommandHandler> logger)
    : IRequestHandler<CreateLoanInterestAccrualCommand, int>
{
    private readonly AccountLoader accountLoader = new(accountRepository);
    private readonly LedgerValidator ledgerValidator = new(ledgerService);

    public async Task<int> Handle(CreateLoanInterestAccrualCommand command, CancellationToken cancellationToken)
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
        AccountValidationHelper.ValidateLoanInterestAccrualAccount(destinationAccount);

        // Build operation entries
        var entries = (
            InternalEntries: new List<InternalOperationEntry>
            {
                new()
                {
                    AccountId = request.DestinationAccountId,
                    Amount = request.Amount,
                }
            },
            ExternalEntries: new List<ExternalOperationEntry>()
        );

        // Load and validate ledger
        var allAccounts = await accountRepository.GetByUserIdAsync(userId, includeInactive: true, cancellationToken);
        var existingOperations = await operationRepository.GetByUserIdAsync(userId, cancellationToken);

        var ledgerSnapshot = ledgerValidator.CreateSnapshot(existingOperations, allAccounts);
        var nextOperationId = GetNextOperationId(ledgerSnapshot);
        var createdAt = DateTime.UtcNow;

        // Simulate operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = nextOperationId,
            UserId = userId,
            Type = DbOperationType.LoanInterestAccrual,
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
            Type = DbOperationType.LoanInterestAccrual,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        var savedOperation = await operationRepository.AddAsync(operationToSave, valuationUpdates, cancellationToken);

        logger.LogInformation("Created loan-interest-accrual operation {OperationId} for user {UserId}.", savedOperation.Id, userId);

        return savedOperation.Id;
    }

    private static int GetNextOperationId(LedgerValidator.LedgerSnapshot snapshot) => snapshot.ExistingOperations.Count == 0
            ? 1
            : snapshot.ExistingOperations.Max(item => item.Id) + 1;
}
