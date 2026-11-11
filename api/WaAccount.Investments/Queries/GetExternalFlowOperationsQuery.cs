using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;
using ContractOperationType = WaAccount.Investments.Dto.OperationType;

namespace WaAccount.Investments.Queries;

public record GetExternalFlowOperationsQuery(
    string UserId,
    IReadOnlyCollection<ContractOperationType> Types,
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

        var domainTypes = query.Types
            .Select(item => item.ToDomain())
            .Distinct()
            .ToList();

        var (operations, totalCount) = await operationRepository.GetExternalFlowOperationsPageAsync(
            query.UserId,
            domainTypes,
            query.Year,
            query.Skip,
            query.Take,
            cancellationToken);

        var relatedAccountIds = operations
            .SelectMany(item => item.InternalOperationEntries.Select(entry => entry.AccountId))
            .Distinct()
            .ToList();

        var accounts = await accountRepository.GetByIdsAsync(query.UserId, relatedAccountIds, cancellationToken);
        var accountLookup = OperationMapping.CreateAccountLookup(accounts);
        var accountCurrenciesById = accounts.ToDictionary(item => item.Id, item => item.CurrencyCode);

        var items = operations
            .Select(operation =>
            {
                if (operation.Type != WaAccount.Investments.Database.Models.OperationType.ExternalFlow)
                {
                    throw new InvalidOperationException($"External-flow list contains unsupported operation type '{operation.Type}'.");
                }

                if (operation.ExternalOperationEntries.Count != 1)
                {
                    throw new InvalidOperationException($"External-flow operation {operation.Id} must contain exactly one external entry.");
                }

                var view = OperationEntryViewResolver.Resolve(operation, accountCurrenciesById);
                var externalEntry = operation.ExternalOperationEntries.Single();
                return new ExternalFlowOperationItem
                {
                    Id = operation.Id,
                    Type = operation.Type.ToContract(),
                    Amount = externalEntry.Amount,
                    Date = operation.Date,
                    SourceAccount = ResolveAccount(view.SourceAccountId, accountLookup),
                    DestinationAccount = ResolveAccount(view.DestinationAccountId, accountLookup),
                    Notes = operation.Description,
                };
            })
            .ToList();

        return new PagedResult<ExternalFlowOperationItem>
        {
            Items = items,
            TotalCount = totalCount,
            HasMore = query.Skip + items.Count < totalCount,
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
