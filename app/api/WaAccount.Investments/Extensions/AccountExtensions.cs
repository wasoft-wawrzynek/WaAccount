using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Helpers;

namespace WaAccount.Investments.Extensions;

public static class AccountExtensions
{
    public static bool IsLoan(this Account account) => account.AccountType == AccountType.Loan;

    public static bool IsCapitalProtected(this Account account) => account.AccountType == AccountType.CapitalProtected;

    public static bool IsMarketValued(this Account account) => account.AccountType == AccountType.MarketValued;

    public static bool IsInMainCurrency(this Account account) => account.CurrencyCode == CurrencyConstants.MainCurrencyCode;

    public static bool HasSameCurrencyAs(this Account account, Account other) => account.CurrencyCode == other.CurrencyCode;
}
