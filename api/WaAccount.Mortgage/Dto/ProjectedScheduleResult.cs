namespace WaAccount.Mortgage.Dto;

public record ProjectedScheduleResult(
    List<Installment> FutureInstallments,
    List<Overpayment> FutureOverpayments,
    DateTime? EstimatedPayoffDate,
    decimal TotalFutureInstallmentCost,
    decimal TotalFutureOverpaymentCost,
    decimal TotalFutureInterest);
