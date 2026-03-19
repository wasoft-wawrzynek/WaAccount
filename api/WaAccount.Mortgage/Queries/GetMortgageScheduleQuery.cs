using MediatR;
using WaAccount.Mortgage.Database.Repositories;
using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Mappers;

namespace WaAccount.Mortgage.Queries;

public record GetMortgageScheduleQuery(int MortgageId, string UserId) : IRequest<MortgageSchedule?>;

public class GetMortgageScheduleQueryHandler(IMortgageRepository mortgageRepository, IScheduleRepository scheduleRepository) : IRequestHandler<GetMortgageScheduleQuery, MortgageSchedule?>
{
    public async Task<MortgageSchedule?> Handle(GetMortgageScheduleQuery query, CancellationToken cancellationToken)
    {
        var mortgage = await mortgageRepository.GetByIdAsync(query.MortgageId, query.UserId, cancellationToken);
        if (mortgage is null)
        {
            return null;
        }

        var latestVersion = await scheduleRepository.GetLatestVersionAsync(query.MortgageId, cancellationToken);
        var sortedEntries = latestVersion?.Entries
            .OrderBy(entry => entry.InstallmentNumber)
            .ToList() ?? [];

        return new MortgageSchedule
        {
            MortgageId = mortgage.Id,
            Name = mortgage.Name,
            TotalInstallments = mortgage.TotalInstallments,
            Disbursements = mortgage.Tranches
                .OrderBy(t => t.Id)
                .Select(t => t.ToDto())
                .ToList(),
            Entries = sortedEntries
                .Select(e => e.ToDto())
                .ToList(),
            InterestRateChanges = mortgage.InterestRateChanges
                .OrderBy(c => c.EffectiveDate)
                .Select(c => c.ToDto())
                .ToList(),
            Overpayments = mortgage.Overpayments
                .OrderBy(o => o.PaymentDate)
                .Select(o => o.ToDto())
                .ToList()
        };
    }
}
