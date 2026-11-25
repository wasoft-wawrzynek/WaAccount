using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;
using DbOperationType = WaAccount.Investments.Database.Models.OperationType;

namespace WaAccount.Investments.Queries;

public record GetExternalFlowSummaryQuery(string UserId) : IRequest<ExternalFlowSummary>;

public class GetExternalFlowSummaryQueryHandler(
    IOperationRepository operationRepository,
    IAccountRepository accountRepository,
    IInvestmentsLedgerService ledgerService) : IRequestHandler<GetExternalFlowSummaryQuery, ExternalFlowSummary>
{
    public async Task<ExternalFlowSummary> Handle(GetExternalFlowSummaryQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var operations = await operationRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var externalOperations = operations
            .Where(item => IsExternalFlowType(item.Type))
            .Select(item =>
            {
                if (item.ExternalOperationEntries.Count != 1)
                {
                    throw new InvalidOperationException($"External-flow operation {item.Id} must contain exactly one external entry.");
                }

                return (Operation: item, ExternalEntry: item.ExternalOperationEntries.Single());
            })
            .ToList();

        var totalDeposited = externalOperations
            .Where(item => item.ExternalEntry.Amount > 0)
            .Sum(item => item.ExternalEntry.Amount);

        var totalNetFlow = externalOperations.Sum(item => item.ExternalEntry.Amount);

        var yearlyPoints = BuildYearlyPoints(externalOperations);
        var yearsInAverage = yearlyPoints.Count;

        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeInactive: true, cancellationToken);
        var activeLoanAccountIds = allAccounts
            .Where(item => item.IsActive && item.AccountType == AccountType.Loan)
            .Select(item => item.Id)
            .ToHashSet();

        var totalInLoans = state.AccountBalances
            .Where(item => activeLoanAccountIds.Contains(item.Key) && item.Value > 0)
            .Sum(item => item.Value);

        return new ExternalFlowSummary
        {
            TotalDeposited = totalDeposited,
            TotalNetFlow = totalNetFlow,
            TotalInLoans = totalInLoans,
            AverageYearlyDeposited = yearsInAverage == 0
                ? 0m
                : decimal.Round(totalDeposited / yearsInAverage, 2, MidpointRounding.AwayFromZero),
            AverageYearlyNetFlow = yearsInAverage == 0
                ? 0m
                : decimal.Round(totalNetFlow / yearsInAverage, 2, MidpointRounding.AwayFromZero),
            YearsInAverage = yearsInAverage,
            YearlyPoints = yearlyPoints,
        };
    }

    private static List<ExternalFlowYearlyPoint> BuildYearlyPoints(List<(Operation Operation, ExternalOperationEntry ExternalEntry)> externalOperations)
    {
        if (externalOperations.Count == 0)
        {
            return [];
        }

        var minYear = externalOperations.Min(item => item.Operation.Date.Year);
        // New operations can't be future-dated, but data stored before that rule may be; include its years.
        var maxYear = Math.Max(externalOperations.Max(item => item.Operation.Date.Year), DateTime.UtcNow.Year);

        var perYear = Enumerable
            .Range(minYear, maxYear - minYear + 1)
            .ToDictionary(
                year => year,
                year => new ExternalFlowYearlyPoint
                {
                    Year = year,
                    Deposited = 0m,
                    NetFlow = 0m,
                });

        foreach (var operation in externalOperations)
        {
            var bucket = perYear[operation.Operation.Date.Year];
            if (operation.ExternalEntry.Amount > 0)
            {
                bucket.Deposited += operation.ExternalEntry.Amount;
            }

            bucket.NetFlow += operation.ExternalEntry.Amount;
        }

        return perYear
            .OrderBy(item => item.Key)
            .Select(item => item.Value)
            .ToList();
    }

    private static bool IsExternalFlowType(DbOperationType type) => type == DbOperationType.ExternalFlow;
}
