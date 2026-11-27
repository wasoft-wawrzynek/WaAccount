using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Extensions;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Queries;

public record GetExternalFlowOperationsQuery(
    string UserId,
    IReadOnlyCollection<ExternalOperationType> Types,
    int? Year,
    int Skip,
    int Take) : IRequest<PagedResult<ExternalFlowOperationItem>>;

public class GetExternalFlowOperationsQueryHandler(
    IOperationRepository operationRepository,
    IAccountRepository accountRepository) : IRequestHandler<GetExternalFlowOperationsQuery, PagedResult<ExternalFlowOperationItem>>
{
    public async Task<PagedResult<ExternalFlowOperationItem>> Handle(GetExternalFlowOperationsQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var selectedTypes = query.Types
            .Distinct()
            .ToHashSet();

        if (selectedTypes.Count == 0)
        {
            selectedTypes =
            [
                ExternalOperationType.Deposit,
                ExternalOperationType.Withdrawal,
                ExternalOperationType.LoanDisbursement,
                ExternalOperationType.LoanRepayment,
            ];
        }

        var skip = Math.Max(query.Skip, 0);
        var take = query.Take <= 0 ? 20 : query.Take;

        // Filtering by kind, counting and paging happen in the database.
        var (operations, totalCount) = await operationRepository.GetExternalFlowOperationsPageAsync(
            query.UserId,
            selectedTypes.Select(ToKind).ToList(),
            query.Year,
            skip,
            take,
            cancellationToken);

        var relatedAccountIds = operations
            .SelectMany(item => item.InternalOperationEntries.Select(entry => entry.AccountId))
            .Distinct()
            .ToList();

        var accounts = await accountRepository.GetByIdsAsync(query.UserId, relatedAccountIds, cancellationToken);
        var accountLookup = OperationMapping.CreateAccountLookup(accounts);
        var accountsById = accounts.ToDictionary(item => item.Id);

        var items = operations
            .Select(operation => MapOperation(operation, selectedTypes, accountLookup, accountsById))
            .Where(item => item is not null)
            .Select(item => item!)
            .ToList();

        return new PagedResult<ExternalFlowOperationItem>
        {
            Items = items,
            TotalCount = totalCount,
            HasMore = skip + operations.Count < totalCount,
        };
    }

    private static ExternalFlowKind ToKind(ExternalOperationType type) => type switch
    {
        ExternalOperationType.Deposit => ExternalFlowKind.Deposit,
        ExternalOperationType.Withdrawal => ExternalFlowKind.Withdrawal,
        ExternalOperationType.LoanDisbursement => ExternalFlowKind.LoanDisbursement,
        ExternalOperationType.LoanRepayment => ExternalFlowKind.LoanRepayment,
        _ => throw new InvalidOperationException($"Unsupported external operation type '{type}'."),
    };

    private static ExternalFlowOperationItem? MapOperation(
        Operation operation,
        ISet<ExternalOperationType> selectedTypes,
        IReadOnlyDictionary<int, OperationAccount> accountLookup,
        IReadOnlyDictionary<int, Account> accountsById)
    {
        var view = OperationEntryViewResolver.Resolve(operation, accountsById);
        var businessType = ResolveBusinessType(operation, view, accountsById);
        if (!businessType.HasValue || !selectedTypes.Contains(businessType.Value))
        {
            return null;
        }

        var signedAmount = ResolveSignedAmount(operation, view, businessType.Value);
        return new ExternalFlowOperationItem
        {
            Id = operation.Id,
            Type = businessType.Value,
            Amount = signedAmount,
            DestinationAmount = view.DestinationAmount,
            Date = operation.Date,
            SourceAccount = ResolveAccount(view.SourceAccountId, accountLookup),
            DestinationAccount = ResolveAccount(view.DestinationAccountId, accountLookup),
            Notes = operation.Description,
        };
    }

    private static ExternalOperationType? ResolveBusinessType(
        Operation operation,
        OperationEntryView view,
        IReadOnlyDictionary<int, Account> accountsById)
    {
        switch (operation.Type)
        {
            case DbOperationType.ExternalFlow:
                return operation.ExternalOperationEntries.Single().Amount > 0
                    ? ExternalOperationType.Deposit
                    : ExternalOperationType.Withdrawal;
            case DbOperationType.Transfer:
            {
                var sourceIsLoan = accountsById[view.SourceAccountId!.Value].IsLoan();
                var destinationIsLoan = accountsById[view.DestinationAccountId!.Value].IsLoan();

                if (destinationIsLoan && !sourceIsLoan)
                {
                    return ExternalOperationType.LoanDisbursement;
                }

                if (sourceIsLoan && !destinationIsLoan)
                {
                    return ExternalOperationType.LoanRepayment;
                }

                return null;
            }
            default:
                return null;
        }
    }

    private static decimal ResolveSignedAmount(
        Operation operation,
        OperationEntryView view,
        ExternalOperationType businessType)
    {
        if (operation.Type == DbOperationType.ExternalFlow)
        {
            return operation.ExternalOperationEntries.Single().Amount;
        }

        return businessType switch
        {
            ExternalOperationType.LoanDisbursement => -view.Amount,
            ExternalOperationType.LoanRepayment => view.Amount,
            _ => view.Amount,
        };
    }

    private static OperationAccount? ResolveAccount(int? accountId, IReadOnlyDictionary<int, OperationAccount> accountLookup)
    {
        if (!accountId.HasValue)
        {
            return null;
        }

        return accountLookup.TryGetValue(accountId.Value, out var account)
            ? account
            : null;
    }
}
