using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Mappers;

namespace WaAccount.Mortgage.Queries;

public record GetMortgageTimelineQuery(int MortgageId, string UserId) : IRequest<MortgageTimeline?>;

public class GetMortgageTimelineQueryHandler(
    IMortgageRepository mortgageRepository,
    IScenarioRepository scheduleRepository) : IRequestHandler<GetMortgageTimelineQuery, MortgageTimeline?>
{
    public async Task<MortgageTimeline?> Handle(GetMortgageTimelineQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var latestVersion = await scheduleRepository.GetMainScenarioAsync(query.MortgageId, cancellationToken);
        var sortedEntries = latestVersion?.Entries
            .OrderBy(e => e.InstallmentNumber)
            .ToList() ?? [];

        var events = new List<MortgageTimelineEvent>();

        foreach (var tranche in mortgage.Disbursements.Where(t => t.DisbursementDate.HasValue).OrderBy(t => t.DisbursementDate))
        {
            events.Add(new DisbursementTimelineEvent
            {
                Date = tranche.DisbursementDate!.Value,
                Amount = tranche.Amount
            });
        }

        var orderedRateChanges = mortgage.InterestRateChanges
            .OrderBy(r => r.EffectiveDate)
            .ToList();

        foreach (var rateChange in orderedRateChanges)
        {
            events.Add(new RateChangeTimelineEvent
            {
                Date = rateChange.EffectiveDate,
                NewWiborRate = rateChange.NewWiborRate,
                BankMargin = mortgage.BankMargin,
                NewTotalRate = rateChange.NewWiborRate + mortgage.BankMargin
            });
        }

        AddProjectedRateChangeEvents(events, orderedRateChanges, mortgage.WiborFrequency, mortgage.BankMargin, sortedEntries);

        foreach (var overpayment in mortgage.Overpayments.OrderBy(o => o.PaymentDate))
        {
            events.Add(new OverpaymentTimelineEvent
            {
                Date = overpayment.PaymentDate,
                Amount = overpayment.Amount,
                AccruedInterest = overpayment.AccruedInterest,
                PrincipalReduction = overpayment.PrincipalReduction
            });
        }

        foreach (var entry in sortedEntries)
        {
            events.Add(new InstallmentTimelineEvent
            {
                Date = entry.PaymentDate,
                InstallmentNumber = entry.InstallmentNumber,
                BalanceBefore = entry.BalanceBefore,
                InstallmentAmount = entry.InstallmentAmount,
                InterestAmount = entry.InterestAmount,
                PrincipalAmount = entry.PrincipalAmount,
                TotalRate = entry.WiborRate + entry.BankMargin,
                IsGracePeriod = entry.IsGracePeriod
            });
        }

        events.Sort((a, b) =>
        {
            var dateCmp = a.Date.CompareTo(b.Date);
            if (dateCmp != 0) return dateCmp;
            return GetEventPriority(a).CompareTo(GetEventPriority(b));
        });

        var pendingDisbursements = mortgage.Disbursements
            .Where(t => !t.DisbursementDate.HasValue)
            .OrderBy(t => t.Id)
            .Select(t => t.ToDto())
            .ToList();

        return new MortgageTimeline
        {
            MortgageId = mortgage.Id,
            Name = mortgage.Name,
            TotalInstallments = mortgage.TotalInstallments,
            Events = events,
            PendingDisbursements = pendingDisbursements
        };
    }

    private static int GetEventPriority(MortgageTimelineEvent e) => e switch
    {
        DisbursementTimelineEvent => 1,
        InstallmentTimelineEvent => 2,
        OverpaymentTimelineEvent => 3,
        RateChangeTimelineEvent => 4,
        _ => 99
    };

    private static void AddProjectedRateChangeEvents(
        ICollection<MortgageTimelineEvent> events,
        IReadOnlyList<WaAccount.Mortgage.Database.Models.InterestRateChange> orderedRateChanges,
        WaAccount.Mortgage.Database.Models.WiborFrequency wiborFrequency,
        decimal bankMargin,
        IReadOnlyList<WaAccount.Mortgage.Database.Models.Installment> sortedEntries)
    {
        if (orderedRateChanges.Count == 0 || sortedEntries.Count == 0)
        {
            return;
        }

        var lastScheduleDate = sortedEntries[^1].PaymentDate.Date;
        var lastKnownDate = orderedRateChanges[^1].EffectiveDate.Date;
        var currentDate = lastKnownDate.AddMonths((int)wiborFrequency);
        while (currentDate <= lastScheduleDate)
        {
            events.Add(new RateChangeTimelineEvent
            {
                Date = currentDate,
                NewWiborRate = null,
                BankMargin = bankMargin,
                NewTotalRate = null
            });

            currentDate = currentDate.AddMonths((int)wiborFrequency);
        }
    }
}