using FluentValidation;
using WaAccount.Investments.Dto;

namespace WaAccount.Investments.Validators;

public class TransferOperationRequestValidator : AbstractValidator<TransferOperationRequest>
{
    public TransferOperationRequestValidator()
    {
        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("Date is required.")
            .NotInFuture();

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0.");

        RuleFor(x => x.SourceAccountId)
            .GreaterThan(0)
            .WithMessage("SourceAccountId is required for transfer operations.");

        RuleFor(x => x.DestinationAccountId)
            .GreaterThan(0)
            .WithMessage("DestinationAccountId is required for transfer operations.");

        RuleFor(x => x)
            .Must(x => x.SourceAccountId != x.DestinationAccountId)
            .WithMessage("Source and destination accounts must be different for transfer operations.");

        RuleFor(x => x.DestinationAmount)
            .GreaterThan(0)
            .When(x => x.DestinationAmount.HasValue)
            .WithMessage("DestinationAmount must be greater than 0 when provided.");

        RuleFor(x => x.Notes)
            .MaximumLength(500)
            .WithMessage("Notes cannot be longer than 500 characters.");
    }
}
