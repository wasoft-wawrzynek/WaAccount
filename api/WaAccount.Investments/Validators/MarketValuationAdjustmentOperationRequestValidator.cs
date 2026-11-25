using FluentValidation;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Validators;

public class MarketValuationAdjustmentOperationRequestValidator : AbstractValidator<MarketValuationAdjustmentOperationRequest>
{
    public MarketValuationAdjustmentOperationRequestValidator()
    {
        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Date is required.")
            .NotInFuture();

        RuleFor(x => x.CurrentAccountValue)
            .GreaterThanOrEqualTo(0)
            .WithMessage("CurrentAccountValue cannot be negative.");

        RuleFor(x => x.DestinationAccountId)
            .GreaterThan(0)
            .WithMessage("DestinationAccountId is required for market valuation adjustment operations.");
    }
}
