using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record RecordInternalTransferCommand(string UserId, RecordInternalTransferRequest Request) : IRequest<int>;

public class RecordInternalTransferCommandHandler(IRetirementAccountRepository accountRepository, IRetirementTransactionRepository transactionRepository, ILogger<RecordInternalTransferCommandHandler> logger) : IRequestHandler<RecordInternalTransferCommand, int>
{
    public async Task<int> Handle(RecordInternalTransferCommand command, CancellationToken cancellationToken)
    {
        var source = await accountRepository.GetByIdAsync(command.Request.SourceAccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Source account {command.Request.SourceAccountId} not found.");

        var target = await accountRepository.GetByIdAsync(command.Request.TargetAccountId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Target account {command.Request.TargetAccountId} not found.");

        var targetAmountForeign = command.Request.TargetAmountForeign;

        // For target PLN accounts, no foreign amount needed
        if (string.Equals(target.Currency, "PLN", StringComparison.OrdinalIgnoreCase))
        {
            targetAmountForeign = null;
        }

        var transaction = new RetirementTransaction
        {
            UserId = command.UserId,
            Date = command.Request.Date,
            TransactionType = TransactionType.InternalTransfer,
            AccountId = source.Id,
            TargetAccountId = target.Id,
            AmountPln = command.Request.AmountPln,
            AmountForeign = targetAmountForeign,
            Note = command.Request.Note,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await transactionRepository.AddAsync(transaction, cancellationToken);
        logger.LogInformation("Recorded internal transfer of {AmountPln} PLN from account {SourceId} to {TargetId}", command.Request.AmountPln, source.Id, target.Id);
        return saved.Id;
    }
}
