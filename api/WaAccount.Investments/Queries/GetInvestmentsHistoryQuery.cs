using MediatR;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetInvestmentsHistoryQuery(string UserId) : IRequest<List<OperationItem>>;

public class GetInvestmentsHistoryQueryHandler(ILoanRepository loanRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService) : IRequestHandler<GetInvestmentsHistoryQuery, List<OperationItem>>
{
    public async Task<List<OperationItem>> Handle(GetInvestmentsHistoryQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var operations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var state = ledgerService.BuildState(operations);
        var loans = await loanRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var loanNames = OperationMapping.CreateLoanNameLookup(loans);

        return state.Operations
            .Select(projection => OperationMapping.ToItem(projection, loanNames))
            .ToList();
    }
}
