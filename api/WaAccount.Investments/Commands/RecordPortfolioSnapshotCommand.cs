using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Degiro.Services;

namespace WaAccount.Investments.Commands;

public record RecordPortfolioSnapshotCommand(string UserId, int AccountId, RecordPortfolioSnapshotRequest Request) : IRequest<int>;

public class RecordPortfolioSnapshotCommandHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository, INbpExchangeRateClient nbpClient, ILogger<RecordPortfolioSnapshotCommandHandler> logger) : IRequestHandler<RecordPortfolioSnapshotCommand, int>
{
    public async Task<int> Handle(RecordPortfolioSnapshotCommand command, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(command.AccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Account {command.AccountId} not found.");

        decimal amountPln;
        decimal? amountForeign = null;

        if (string.Equals(account.Currency, "PLN", StringComparison.OrdinalIgnoreCase))
        {
            if (!command.Request.ValueForeign.HasValue)
            {
                throw new InvalidOperationException("ValueForeign is required for PLN accounts (it is the PLN value).");
            }

            amountPln = command.Request.ValueForeign.Value;
        }
        else
        {
            if (!command.Request.ValueForeign.HasValue)
            {
                throw new InvalidOperationException($"ValueForeign is required for {account.Currency} accounts.");
            }

            amountForeign = command.Request.ValueForeign;

            var rate = await nbpClient.GetRateToPlnAsync(account.Currency, command.Request.Date, cancellationToken);
            if (rate == null)
            {
                throw new InvalidOperationException($"Could not fetch NBP exchange rate for {account.Currency} on {command.Request.Date:yyyy-MM-dd}.");
            }

            amountPln = amountForeign.Value * rate.Rate;
            logger.LogInformation("Portfolio snapshot: {Foreign} {Currency} = {Pln} PLN (rate {Rate} from {Date:yyyy-MM-dd})", amountForeign, account.Currency, amountPln, rate.Rate, rate.EffectiveDate);
        }

        var transaction = new RetirementTransaction
        {
            UserId = command.UserId,
            Date = command.Request.Date,
            TransactionType = TransactionType.PortfolioValuationSnapshot,
            AccountId = account.Id,
            AmountPln = amountPln,
            AmountForeign = amountForeign,
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await transactionRepository.AddAsync(transaction, cancellationToken);
        logger.LogInformation("Recorded portfolio snapshot of {AmountPln} PLN for account {AccountId}", amountPln, command.AccountId);
        return saved.Id;
    }
}
