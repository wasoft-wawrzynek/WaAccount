using FluentValidation;

namespace WaAccount.Investments.Validators;

public static class OperationDateRules
{
    /// <summary>
    /// Operations record things that already happened, so dates after today are rejected.
    /// One day of grace covers clients ahead of UTC (e.g. just after midnight in Poland).
    /// </summary>
    public static IRuleBuilderOptions<T, DateTime> NotInFuture<T>(this IRuleBuilder<T, DateTime> ruleBuilder) => ruleBuilder
            .Must(date => !IsInFuture(date, DateTime.UtcNow))
            .WithMessage("Date cannot be in the future.");

    public static bool IsInFuture(DateTime date, DateTime utcNow)
    {
        var utcDate = date.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(date, DateTimeKind.Utc)
            : date.ToUniversalTime();

        return utcDate.Date > utcNow.Date.AddDays(1);
    }
}
