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

public record CreateExternalFlowCommand(string UserId, ExternalFlowOperationRequest Request) : IRequest<int>;

public class CreateExternalFlowCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService,
    ILogger<CreateExternalFlowCommandHandler> logger)
    : IRequestHandler<CreateExternalFlowCommand, int>
{
    private readonly AccountLoader accountLoader = new(accountRepository);
    private readonly LedgerValidator ledgerValidator = new(ledgerService);

    public async Task<int> Handle(CreateExternalFlowCommand command, CancellationToken cancellationToken)
    {
        var (userId, request) = command;

        // Normalize input
        var operationDate = NormalizeHelper.NormalizeDate(request.Date);
        var operationNotes = NormalizeHelper.NormalizeNotes(request.Notes);

        // Load accounts
        var accountMap = await accountLoader.LoadAsync(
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

        // Validate accounts are active
        accountLoader.EnsureActive(sourceAccount, request.SourceAccountId, "source");
        accountLoader.EnsureActive(destinationAccount, request.DestinationAccountId, "destination");

        // Validate account kinds
        AccountValidationHelper.ValidateExternalFlowAccounts(sourceAccount, destinationAccount, request.DestinationAmount);

        // Build operation entries
        var account = sourceAccount ?? destinationAccount;
        var isMainCurrency = InvestmentsCurrency.IsMainCurrencyCode(account?.CurrencyCode);
        var resolvedDestinationAmount = isMainCurrency ? null : request.DestinationAmount;
        var entries = BuildEntries(request.SourceAccountId, request.DestinationAccountId, request.Amount, resolvedDestinationAmount);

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
            Type = DbOperationType.ExternalFlow,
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
            Type = DbOperationType.ExternalFlow,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = createdAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        var savedOperation = await operationRepository.AddAsync(operationToSave, valuationUpdates, cancellationToken);

        logger.LogInformation(
            "Created external-flow operation {OperationId} for user {UserId}.",
            savedOperation.Id,
            userId);

        return savedOperation.Id;
    }

    private static (List<InternalOperationEntry> InternalEntries, List<ExternalOperationEntry> ExternalEntries) BuildEntries(
        int? sourceAccountId,
        int? destinationAccountId,
        decimal amount,
        decimal? destinationAmount)
    {
        if (destinationAccountId.HasValue)
        {
            return (
                new List<InternalOperationEntry>
                {
                    new()
                    {
                        AccountId = destinationAccountId.Value,
                        Amount = destinationAmount ?? amount,
                    }
                },
                new List<ExternalOperationEntry>
                {
                    new()
                    {
                        Amount = amount,
                        CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
                    }
                }
            );
        }

        if (sourceAccountId.HasValue)
        {
            return (
                new List<InternalOperationEntry>
                {
                    new()
                    {
                        AccountId = sourceAccountId.Value,
                        Amount = -(destinationAmount ?? amount),
                    }
                },
                new List<ExternalOperationEntry>
                {
                    new()
                    {
                        Amount = -amount,
                        CurrencyCode = InvestmentsCurrency.MainCurrencyCode,
                    }
                }
            );
        }

        throw new InvalidOperationException("External flow requires source or destination account.");
    }

    private static int GetNextOperationId(LedgerValidator.LedgerSnapshot snapshot) => snapshot.ExistingOperations.Count == 0
            ? 1
            : snapshot.ExistingOperations.Max(item => item.Id) + 1;
}
