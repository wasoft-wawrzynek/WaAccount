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

public record UpdateExternalFlowCommand(int OperationId, string UserId, ExternalFlowOperationRequest Request) : IRequest;

public class UpdateExternalFlowCommandHandler(
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInvestmentsLedgerService ledgerService,
    ILogger<UpdateExternalFlowCommandHandler> logger)
    : IRequestHandler<UpdateExternalFlowCommand>
{
    private readonly AccountLoader accountLoader = new(accountRepository);
    private readonly LedgerValidator ledgerValidator = new(ledgerService);

    public async Task Handle(UpdateExternalFlowCommand command, CancellationToken cancellationToken)
    {
        var (operationId, userId, request) = command;

        // Get existing operation
        var existingOperation = await operationRepository.GetByIdAsync(operationId, userId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {operationId} not found.");

        OperationTypeGuard.EnsureType(existingOperation, DbOperationType.ExternalFlow);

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

        // Simulate updated operation to validate ledger
        var simulatedOperation = new Operation
        {
            Id = operationId,
            UserId = userId,
            Type = DbOperationType.ExternalFlow,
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
            Type = DbOperationType.ExternalFlow,
            Date = operationDate,
            Description = operationNotes,
            CreatedAt = existingOperation.CreatedAt,
            InternalOperationEntries = entries.InternalEntries,
            ExternalOperationEntries = entries.ExternalEntries
        };

        await operationRepository.UpdateAsync(operationToUpdate, valuationUpdates, cancellationToken);

        logger.LogInformation("Updated external-flow operation {OperationId} for user {UserId}.", operationId, userId);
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
}
