using FluentValidation;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Validators;

public class LoanInterestAccrualOperationRequestValidator : AbstractValidator<LoanInterestAccrualOperationRequest>
{
    public LoanInterestAccrualOperationRequestValidator()
    {
        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Date is required.")
            .NotInFuture();

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.DestinationAccountId)
            .GreaterThan(0)
            .WithMessage("DestinationAccountId is required for loan interest accrual operations.");

        RuleFor(x => x.Notes)
            .MaximumLength(500)
            .WithMessage("Notes cannot be longer than 500 characters.");
    }
}
