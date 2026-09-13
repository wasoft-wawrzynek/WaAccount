using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Commands;

public record CreateSelfLoanCommand(string UserId, CreateSelfLoanRequest Request) : IRequest<int>;

public class CreateSelfLoanCommandHandler(ISelfLoanRepository repository, IConfiguration configuration, ILogger<CreateSelfLoanCommandHandler> logger) : IRequestHandler<CreateSelfLoanCommand, int>
{
    public async Task<int> Handle(CreateSelfLoanCommand command, CancellationToken cancellationToken)
    {
        var defaultRate = configuration.GetValue<decimal?>("Investments:SelfLoanInterestRate") ?? 2m;

        var loan = new WaAccount.Investments.Database.Models.SelfLoan
        {
            UserId = command.UserId,
            Name = command.Request.Name,
            InterestRatePercent = command.Request.InterestRatePercent ?? defaultRate,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var saved = await repository.AddAsync(loan, cancellationToken);

        logger.LogInformation("Created self-loan {LoanId} '{Name}' for user {UserId}", saved.Id, saved.Name, command.UserId);

        return saved.Id;
    }
}
