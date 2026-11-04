using MediatR;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Queries;

public record GetExternalFlowSummaryQuery(string UserId) : IRequest<ExternalFlowSummary>;

public class GetExternalFlowSummaryQueryHandler(
    IInvestmentOperationRepository operationRepository,
    IInvestmentAccountRepository accountRepository,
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
            .ToList();

        var totalDeposited = externalOperations
            .Where(item => item.Type == InvestmentOperationType.Deposit)
            .Sum(item => item.Amount);

        var totalNetFlow = externalOperations.Sum(CalculateNetFlowContribution);

        var yearlyPoints = BuildYearlyPoints(externalOperations);
        var yearsInAverage = yearlyPoints.Count;

        var state = await ledgerService.BuildStateAsync(request.UserId, cancellationToken);
        var allAccounts = await accountRepository.GetByUserIdAsync(request.UserId, includeArchived: true, cancellationToken);
        var activeLoanAccountIds = allAccounts
            .Where(item => !item.IsArchived && item.Kind == InvestmentAccountKind.Loan)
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

    private static List<ExternalFlowYearlyPoint> BuildYearlyPoints(List<InvestmentOperation> externalOperations)
    {
        if (externalOperations.Count == 0)
        {
            return [];
        }

        var minYear = externalOperations.Min(item => item.Date.Year);
        var maxYear = Math.Max(minYear, DateTime.UtcNow.Year);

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
            var bucket = perYear[operation.Date.Year];
            if (operation.Type == InvestmentOperationType.Deposit)
            {
                bucket.Deposited += operation.Amount;
            }

            bucket.NetFlow += CalculateNetFlowContribution(operation);
        }

        return perYear
            .OrderBy(item => item.Key)
            .Select(item => item.Value)
            .ToList();
    }

    private static decimal CalculateNetFlowContribution(InvestmentOperation operation)
    {
        return operation.Type switch
        {
            InvestmentOperationType.Deposit => operation.Amount,
            InvestmentOperationType.LoanRepayment => operation.Amount,
            InvestmentOperationType.LoanDisbursement => -operation.Amount,
            _ => 0m,
        };
    }

    private static bool IsExternalFlowType(InvestmentOperationType type)
    {
        return type == InvestmentOperationType.Deposit
            || type == InvestmentOperationType.LoanDisbursement
            || type == InvestmentOperationType.LoanRepayment;
    }
}
