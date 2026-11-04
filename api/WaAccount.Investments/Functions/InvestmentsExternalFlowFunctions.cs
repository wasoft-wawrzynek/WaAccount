using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using WaAccount.Common.Auth;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;

namespace WaAccount.Investments.Functions;

public class InvestmentsExternalFlowFunctions(UserContext userContext, ISender sender)
{
    private static readonly OperationType[] DefaultTypes =
    [
        OperationType.Deposit,
        OperationType.LoanDisbursement,
        OperationType.LoanRepayment,
    ];

    [Function("Investments_GetExternalFlowSummary")]
    public async Task<IActionResult> GetSummary([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/external-flows/summary")] HttpRequest request)
    {
        var result = await sender.Send(new GetExternalFlowSummaryQuery(userContext.UserId ?? string.Empty));
        return new OkObjectResult(result);
    }

    [Function("Investments_GetExternalFlowOperations")]
    public async Task<IActionResult> GetOperations([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/external-flows/operations")] HttpRequest request)
    {
        var types = ParseTypes(request);
        if (types is null)
        {
            return new BadRequestObjectResult("Invalid types filter.");
        }

        var yearRaw = request.Query["year"].FirstOrDefault();
        int? year = null;
        if (!string.IsNullOrWhiteSpace(yearRaw))
        {
            if (!int.TryParse(yearRaw, out var parsedYear) || parsedYear < 1)
            {
                return new BadRequestObjectResult("Invalid year filter.");
            }

            year = parsedYear;
        }

        var skip = int.TryParse(request.Query["skip"], out var parsedSkip) ? Math.Max(parsedSkip, 0) : 0;
        var take = int.TryParse(request.Query["take"], out var parsedTake) ? parsedTake : 20;
        take = Math.Clamp(take, 1, 100);

        var result = await sender.Send(new GetExternalFlowOperationsQuery(
            userContext.UserId ?? string.Empty,
            types,
            year,
            skip,
            take));

        return new OkObjectResult(result);
    }

    private static List<OperationType>? ParseTypes(HttpRequest request)
    {
        var tokens = request.Query["types"]
            .SelectMany(value => value is null
                ? []
                : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToList();

        if (tokens.Count == 0)
        {
            return [.. DefaultTypes];
        }

        var result = new List<OperationType>();
        foreach (var token in tokens)
        {
            OperationType type;
            if (int.TryParse(token, out var rawInt))
            {
                if (!Enum.IsDefined(typeof(OperationType), rawInt))
                {
                    return null;
                }

                type = (OperationType)rawInt;
            }
            else if (!Enum.TryParse<OperationType>(token, ignoreCase: true, out type))
            {
                return null;
            }

            if (type != OperationType.Deposit
                && type != OperationType.LoanDisbursement
                && type != OperationType.LoanRepayment)
            {
                return null;
            }

            result.Add(type);
        }

        return result.Distinct().ToList();
    }
}
