using WaAccount.Mortgage.Dto;
using WaAccount.Mortgage.Extensions;
using DbModels = WaAccount.Mortgage.Database.Models;
using DomainModels = WaAccount.Mortgage.Domain.Models;

namespace WaAccount.Mortgage.Mappers;

public static class ScheduleMapper
{
    public static DomainModels.Disbursement ToDomain(this DbModels.MortgageTranche tranche)
    {
        if (!tranche.DisbursementDate.HasValue)
            throw new InvalidOperationException($"Tranche {tranche.Id} has no disbursement date.");

        return new DomainModels.Disbursement(
            DateTime.SpecifyKind(tranche.DisbursementDate.Value, DateTimeKind.Utc).Normalize(),
            tranche.Amount);
    }

    public static DomainModels.InterestRateChange ToDomain(this DbModels.InterestRateChange change, decimal bankMargin) 
        => new(DateTime.SpecifyKind(change.EffectiveDate, DateTimeKind.Utc).Normalize(), change.NewWiborRate + bankMargin);

    public static DomainModels.Overpayment ToDomain(this DbModels.Overpayment overpayment) 
        => new(DateTime.SpecifyKind(overpayment.PaymentDate, DateTimeKind.Utc).Normalize(), overpayment.Amount);

    public static DbModels.ScheduleEntry ToDb(this DomainModels.ScheduleEntry entry, int mortgageId, decimal bankMargin)
        => new()
        {
            MortgageId = mortgageId,
            InstallmentNumber = entry.InstallmentNumber,
            PaymentDate = entry.PaymentDate.Normalize(),
            BalanceBefore = entry.BalanceBefore,
            InstallmentAmount = entry.Payment.InstallmentAmount,
            InterestAmount = entry.Payment.InterestAmount,
            PrincipalAmount = entry.Payment.PrincipalAmount,
            DaysInPeriod = entry.DaysInPeriod,
            WiborRate = entry.AnnualInterestRate - bankMargin,
            BankMargin = bankMargin,
            IsGracePeriod = entry.IsGracePeriod
        };

    public static TrancheDto ToDto(this DbModels.MortgageTranche tranche)
        => new()
        {
            Id = tranche.Id,
            Amount = tranche.Amount,
            DisbursementDate = tranche.DisbursementDate
        };

    public static ScheduleEntryDto ToDto(this DbModels.ScheduleEntry entry)
        => new()
        {
            InstallmentNumber = entry.InstallmentNumber,
            PaymentDate = entry.PaymentDate,
            BalanceBefore = entry.BalanceBefore,
            InstallmentAmount = entry.InstallmentAmount,
            InterestAmount = entry.InterestAmount,
            PrincipalAmount = entry.PrincipalAmount,
            DaysInPeriod = entry.DaysInPeriod,
            WiborRate = entry.WiborRate,
            BankMargin = entry.BankMargin,
            TotalRate = entry.WiborRate + entry.BankMargin,
            IsGracePeriod = entry.IsGracePeriod
        };

    public static InterestRateChangeDto ToDto(this DbModels.InterestRateChange change)
        => new()
        {
            Id = change.Id,
            NewWiborRate = change.NewWiborRate,
            EffectiveDate = change.EffectiveDate,
            CreatedAt = change.CreatedAt
        };

    public static OverpaymentDto ToDto(this DbModels.Overpayment overpayment)
        => new()
        {
            Id = overpayment.Id,
            Amount = overpayment.Amount,
            PaymentDate = overpayment.PaymentDate,
            AccruedInterest = overpayment.AccruedInterest,
            PrincipalReduction = overpayment.PrincipalReduction,
            CreatedAt = overpayment.CreatedAt
        };
}