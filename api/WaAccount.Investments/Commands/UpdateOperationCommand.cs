using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Commands;

public record UpdateOperationCommand(int OperationId, string UserId, UpdateOperationRequest Request) : IRequest;

public class UpdateOperationCommandHandler(ILoanRepository loanRepository, IInvestmentOperationRepository operationRepository, IInvestmentsLedgerService ledgerService, ILogger<UpdateOperationCommandHandler> logger) : IRequestHandler<UpdateOperationCommand>
{
    public async Task Handle(UpdateOperationCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.UserId))
        {
            throw new InvalidOperationException("User id is required.");
        }

        var currentOperation = await operationRepository.GetByIdAsync(command.OperationId, command.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"Operation {command.OperationId} not found.");

        var type = InvestmentOperationRules.ParseType(command.Request.Type);
        InvestmentOperationRules.ValidatePayload(type, command.Request.Amount, command.Request.Date, command.Request.LoanId, command.Request.InterestYear);

        if (command.Request.LoanId.HasValue)
        {
            var loan = await loanRepository.GetByIdAsync(command.Request.LoanId.Value, command.UserId, cancellationToken);
            if (loan is null)
            {
                throw new InvalidOperationException($"Loan {command.Request.LoanId.Value} not found.");
            }
        }

        var existingOperations = await operationRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var simulatedOperation = new InvestmentOperation
        {
            Id = command.OperationId,
            UserId = command.UserId,
            LoanId = command.Request.LoanId,
            Type = type,
            Amount = command.Request.Amount,
            Date = NormalizeDate(command.Request.Date),
            InterestYear = command.Request.InterestYear,
            Notes = command.Request.Notes,
            CreatedAt = currentOperation.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        var simulatedOperations = existingOperations
            .Where(item => item.Id != command.OperationId)
            .Concat([simulatedOperation])
            .ToList();

        ledgerService.BuildState(simulatedOperations);

        currentOperation.Type = type;
        currentOperation.Amount = command.Request.Amount;
        currentOperation.Date = NormalizeDate(command.Request.Date);
        currentOperation.LoanId = command.Request.LoanId;
        currentOperation.InterestYear = command.Request.InterestYear;
        currentOperation.Notes = command.Request.Notes;
        currentOperation.UpdatedAt = DateTime.UtcNow;

        await operationRepository.UpdateAsync(currentOperation, cancellationToken);
        logger.LogInformation("Updated investment operation {OperationId} for user {UserId}.", command.OperationId, command.UserId);
    }

    private static DateTime NormalizeDate(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

        return utc;
    }
}
