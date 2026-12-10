using WaAccount.Mortgage.Domain.Models;

namespace WaAccount.Mortgage.Domain;

public class ScheduleGenerationResult
{
    public List<Installment> Entries { get; init; } = [];
    public List<OverpaymentBreakdown> OverpaymentBreakdowns { get; init; } = [];
}