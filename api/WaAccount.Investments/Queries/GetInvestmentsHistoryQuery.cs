using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetInvestmentsHistoryQuery(string UserId) : IRequest<List<OperationItem>>;

public class GetInvestmentsHistoryQueryHandler(IInvestmentAccountRepository accountRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetInvestmentsHistoryQuery, List<OperationItem>>
{
    public async Task<List<OperationItem>> Handle(GetInvestmentsHistoryQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var operations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var accounts = await accountRepository.GetByUserIdAsync(request.UserId, includeArchived: true, cancellationToken);
        var accountKindsById = accounts.ToDictionary(item => item.Id, item => item.Kind);
        var state = ledgerService.BuildState(operations, accountKindsById);
        var accountNames = OperationMapping.CreateAccountNameLookup(accounts);

        return state.Operations
            .Select(projection => OperationMapping.ToItem(projection, accountNames))
            .ToList();
    }
}
