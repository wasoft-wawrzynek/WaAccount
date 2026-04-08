using WaAccount.Mortgage.Domain.Models;

namespace WaAccount.Mortgage.Domain.Exceptions;

public class OverpaymentExceedsBalanceException(decimal balance, OverpaymentBreakdown overpayment)
    : InvalidOperationException("Overpayment exceeds remaining principal.")
{
    public decimal Balance { get; } = balance;
    public OverpaymentBreakdown Overpayment { get; } = overpayment;
}
