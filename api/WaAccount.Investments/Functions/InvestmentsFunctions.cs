using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using WaAccount.Common.Auth;
using WaAccount.Investments.Commands;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Queries;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Functions;

public class InvestmentsFunctions(ILogger<InvestmentsFunctions> logger, UserContext userContext, IInvestmentsAccessService accessService, ISender sender)
{
    [Function("Investments_GetAccounts")]
    public async Task<IActionResult> GetAccounts([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/accounts")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetAccountsQuery(userContext.UserId!), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_CreateAccount")]
    public async Task<IActionResult> CreateAccount([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/accounts")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<CreateAccountRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var id = await sender.Send(new CreateAccountCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateAccount")]
    public async Task<IActionResult> UpdateAccount([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/accounts/{id:int}")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<UpdateAccountRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        await sender.Send(new UpdateAccountCommand(userContext.UserId!, id, body), request.HttpContext.RequestAborted);
        return new OkResult();
    }

    [Function("Investments_DeactivateAccount")]
    public async Task<IActionResult> DeactivateAccount([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "investments/accounts/{id:int}")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        await sender.Send(new DeactivateAccountCommand(userContext.UserId!, id), request.HttpContext.RequestAborted);
        return new OkResult();
    }

    [Function("Investments_GetAccountTransactions")]
    public async Task<IActionResult> GetAccountTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/accounts/{id:int}/transactions")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetAccountTransactionsQuery(userContext.UserId!, id), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_RecordDeposit")]
    public async Task<IActionResult> RecordDeposit([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/deposit")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<RecordExternalDepositRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var txId = await sender.Send(new RecordExternalDepositCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = txId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_RecordWithdrawal")]
    public async Task<IActionResult> RecordWithdrawal([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/withdrawal")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<RecordExternalWithdrawalRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var txId = await sender.Send(new RecordExternalWithdrawalCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = txId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_RecordTransfer")]
    public async Task<IActionResult> RecordTransfer([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/transfer")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<RecordInternalTransferRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var txId = await sender.Send(new RecordInternalTransferCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = txId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_RecordInterest")]
    public async Task<IActionResult> RecordInterest([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/accounts/{id:int}/interest")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<RecordInterestCreditRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var txId = await sender.Send(new RecordInterestCreditCommand(userContext.UserId!, id, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = txId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_RecordSnapshot")]
    public async Task<IActionResult> RecordSnapshot([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/accounts/{id:int}/snapshot")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<RecordPortfolioSnapshotRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var txId = await sender.Send(new RecordPortfolioSnapshotCommand(userContext.UserId!, id, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = txId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_GetSummary")]
    public async Task<IActionResult> GetSummary([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/summary")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetPortfolioSummaryQuery(userContext.UserId!), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_GetDiversification")]
    public async Task<IActionResult> GetDiversification([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/diversification")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetDiversificationQuery(userContext.UserId!), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_GetProfitability")]
    public async Task<IActionResult> GetProfitability([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/profitability")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetProfitabilityQuery(userContext.UserId!), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_GetLoans")]
    public async Task<IActionResult> GetLoans([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/loans")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetSelfLoansQuery(userContext.UserId!), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_GetLoanTransactions")]
    public async Task<IActionResult> GetLoanTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/loans/{id:int}")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var (loan, transactions) = await sender.Send(new GetSelfLoanTransactionsQuery(userContext.UserId!, id), request.HttpContext.RequestAborted);
        return new OkObjectResult(new { loan, transactions });
    }

    [Function("Investments_CreateLoan")]
    public async Task<IActionResult> CreateLoan([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/loans")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<CreateSelfLoanRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var loanId = await sender.Send(new CreateSelfLoanCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = loanId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_UpdateSelfLoan")]
    public async Task<IActionResult> UpdateSelfLoan([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/loans/{id:int}")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<UpdateSelfLoanRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        await sender.Send(new UpdateSelfLoanCommand(userContext.UserId!, id, body), request.HttpContext.RequestAborted);
        return new OkResult();
    }

    [Function("Investments_RecordLoanRepayment")]
    public async Task<IActionResult> RecordLoanRepayment([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/loan-repayment")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<RecordLoanRepaymentRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var txId = await sender.Send(new RecordLoanRepaymentCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = txId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_RecordLoanWithdrawal")]
    public async Task<IActionResult> RecordLoanWithdrawal([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/loan-withdrawal")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<RecordLoanWithdrawalRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var txId = await sender.Send(new RecordLoanWithdrawalCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = txId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_GetHistory")]
    public async Task<IActionResult> GetHistory([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/history")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetExternalTransactionsQuery(userContext.UserId!), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_CapitaliseLoanInterest")]
    public async Task<IActionResult> CapitaliseLoanInterest([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/loans/{id:int}/capitalise-interest")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var interest = await sender.Send(new CapitaliseSelfLoanInterestCommand(userContext.UserId!, id), request.HttpContext.RequestAborted);
        return new OkObjectResult(new { interest });
    }

    [Function("Investments_GetAccountAccess")]
    public async Task<IActionResult> GetAccountAccess([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "investments/accounts/{id:int}/access")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var result = await sender.Send(new GetAccountAccessQuery(userContext.UserId!, id), request.HttpContext.RequestAborted);
        return new OkObjectResult(result);
    }

    [Function("Investments_GrantAccountAccess")]
    public async Task<IActionResult> GrantAccountAccess([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "investments/accounts/{id:int}/access")] HttpRequest request, int id)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<GrantAccountAccessRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        var accessId = await sender.Send(new GrantAccountAccessCommand(userContext.UserId!, id, body), request.HttpContext.RequestAborted);
        return new ObjectResult(new { id = accessId }) { StatusCode = StatusCodes.Status201Created };
    }

    [Function("Investments_RevokeAccountAccess")]
    public async Task<IActionResult> RevokeAccountAccess([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "investments/accounts/{id:int}/access/{accessId:int}")] HttpRequest request, int id, int accessId)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        await sender.Send(new RevokeAccountAccessCommand(userContext.UserId!, id, accessId), request.HttpContext.RequestAborted);
        return new OkResult();
    }

    [Function("Investments_ReorderAccounts")]
    public async Task<IActionResult> ReorderAccounts([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "investments/accounts/reorder")] HttpRequest request)
    {
        if (!await accessService.IsEnabledAsync(userContext.UserId ?? string.Empty, request.HttpContext.RequestAborted))
            return new StatusCodeResult(StatusCodes.Status403Forbidden);

        var body = await request.ReadFromJsonAsync<ReorderAccountsRequest>();
        if (body == null) return new BadRequestObjectResult("Invalid request body.");

        await sender.Send(new ReorderAccountsCommand(userContext.UserId!, body), request.HttpContext.RequestAborted);
        return new OkResult();
    }
}
