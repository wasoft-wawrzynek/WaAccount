using FluentValidation;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Validators;

public class ExternalFlowOperationRequestValidator : AbstractValidator<ExternalFlowOperationRequest>
{
    public ExternalFlowOperationRequestValidator()
    {
        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Date is required.")
            .NotInFuture();

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0.");

        RuleFor(x => x)
            .Must(x => (x.SourceAccountId.HasValue && !x.DestinationAccountId.HasValue) ||
                       (!x.SourceAccountId.HasValue && x.DestinationAccountId.HasValue))
            .WithMessage("External flow requires exactly one of SourceAccountId or DestinationAccountId.");

        RuleFor(x => x.DestinationAmount)
            .GreaterThan(0)
            .When(x => x.DestinationAmount.HasValue)
            .WithMessage("DestinationAmount must be greater than 0 when provided.");

        RuleFor(x => x.Notes)
            .MaximumLength(500)
            .WithMessage("Notes cannot be longer than 500 characters.");
    }
}
