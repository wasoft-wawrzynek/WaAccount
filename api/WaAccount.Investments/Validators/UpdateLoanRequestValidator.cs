using FluentValidation;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Validators;

public class UpdateLoanRequestValidator : AbstractValidator<UpdateLoanRequest>
{
    public UpdateLoanRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Loan name is required.")
            .MaximumLength(120)
            .WithMessage("Loan name cannot be longer than 120 characters.");

        RuleFor(x => x.Purpose)
            .MaximumLength(500)
            .WithMessage("Purpose cannot be longer than 500 characters.");
    }
}
