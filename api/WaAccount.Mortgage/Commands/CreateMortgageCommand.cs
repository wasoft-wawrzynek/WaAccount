using MediatR;
using Microsoft.Extensions.Logging;
using WaAccount.Mortgage.Database.Models;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Services;

namespace WaAccount.Mortgage.Commands;

public record CreateMortgageCommand(string UserId, CreateMortgageRequest Request) : IRequest<int>;

public class CreateMortgageCommandHandler(
    IMortgageRepository mortgageRepository,
    IScheduleRepository scheduleRepository,
    ILogger<CreateMortgageCommandHandler> logger) : IRequestHandler<CreateMortgageCommand, int>
{
    public async Task<int> Handle(CreateMortgageCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;

        var mortgage = new Database.Models.Mortgage
        {
            UserId = command.UserId,
            Name = request.Name,
            TotalInstallments = request.TotalInstallments,
            GracePeriodMonths = request.GracePeriodMonths,
            WiborFrequency = request.WiborFrequency,
            BankMargin = request.BankMargin,
            InstallmentDay = request.InstallmentDay,
            CreatedAt = DateTime.UtcNow,
            Tranches = request.Tranches.Select(t => new MortgageTranche
            {
                Amount = t.Amount,
                DisbursementDate = DateTime.SpecifyKind(t.DisbursementDate, DateTimeKind.Utc),
                CreatedAt = DateTime.UtcNow
            }).ToList()
        };

        var savedMortgage = await mortgageRepository.AddAsync(mortgage, cancellationToken);

        var orderedTranches = request.Tranches
            .Select(t => (DisbursementDate: DateTime.SpecifyKind(t.DisbursementDate, DateTimeKind.Utc), Amount: t.Amount))
            .OrderBy(t => t.DisbursementDate)
            .ToList();

        var firstDisbursementDate = orderedTranches.First().DisbursementDate;
        var initialPrincipal = orderedTranches
            .Where(t => t.DisbursementDate == firstDisbursementDate)
            .Sum(t => t.Amount);
        var pendingTranches = orderedTranches
            .Where(t => t.DisbursementDate > firstDisbursementDate)
            .ToList();

        var effectiveTotalInstallments = MortgageScheduleCalculator.GetEffectiveTotalInstallments(
            request.TotalInstallments, firstDisbursementDate, request.InstallmentDay);

        var entries = MortgageScheduleCalculator.GenerateSchedule(
            savedMortgage.Id,
            initialPrincipal,
            request.BankMargin,
            request.InitialWiborRate,
            1,
            effectiveTotalInstallments,
            firstDisbursementDate,
            request.InstallmentDay,
            request.WiborFrequency,
            request.GracePeriodMonths,
            pendingTranches);

        var scheduleVersion = new ScheduleVersion
        {
            MortgageId = savedMortgage.Id,
            Trigger = ScheduleVersionTrigger.Initial,
            CreatedAt = DateTime.UtcNow
        };

        await scheduleRepository.AddVersionAsync(scheduleVersion, entries, cancellationToken);

        logger.LogInformation("Created mortgage {MortgageId} with {InstallmentCount} installments for user {UserId}",
            savedMortgage.Id, entries.Count, command.UserId);

        return savedMortgage.Id;
    }
}
