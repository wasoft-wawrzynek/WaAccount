using FluentValidation;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Validators;

public class UpdateAccountRequestValidator : AbstractValidator<UpdateAccountRequest>
{
    public UpdateAccountRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Account name is required.")
            .MaximumLength(120)
            .WithMessage("Account name cannot be longer than 120 characters.");

        RuleFor(x => x.Purpose)
            .MaximumLength(500)
            .WithMessage("Purpose cannot be longer than 500 characters.");

        RuleFor(x => x.CurrencyCode)
            .Must(code => code?.Trim().Length == 3)
            .WithMessage("CurrencyCode must be a 3-letter ISO code.");

        RuleFor(x => x.Kind)
            .IsInEnum()
            .WithMessage("Unsupported account kind.");

        RuleFor(x => x.Liquidity)
            .IsInEnum()
            .WithMessage("Unsupported account liquidity.");
    }
}
