using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Queries;

public record GetExternalFlowOperationsQuery(
    string UserId,
    IReadOnlyCollection<OperationType> Types,
    int? Year,
    int Skip,
    int Take) : IRequest<PagedResult<ExternalFlowOperationItem>>;

public class GetExternalFlowOperationsQueryHandler(
    IInvestmentOperationRepository operationRepository,
    IInvestmentAccountRepository accountRepository) : IRequestHandler<GetExternalFlowOperationsQuery, PagedResult<ExternalFlowOperationItem>>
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
            .SelectMany(item => new[] { item.SourceAccountId, item.DestinationAccountId })
            .Where(item => item.HasValue)
            .Select(item => item!.Value)
            .Distinct()
            .ToList();

        var accounts = await accountRepository.GetByIdsAsync(query.UserId, relatedAccountIds, cancellationToken);
        var accountLookup = OperationMapping.CreateAccountLookup(accounts);

        var items = operations.Select(operation => new ExternalFlowOperationItem
        {
            Id = operation.Id,
            Type = operation.Type.ToContract(),
            Amount = operation.Amount,
            Date = operation.Date,
            SourceAccount = ResolveAccount(operation.SourceAccountId, accountLookup),
            DestinationAccount = ResolveAccount(operation.DestinationAccountId, accountLookup),
            Notes = operation.Notes,
        }).ToList();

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
