using FluentValidation;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.UpdateContract;

public sealed class UpdateContractCommandValidator : AbstractValidator<UpdateContractCommand>
{
    public UpdateContractCommandValidator()
    {
        RuleFor(x => x.ContractId)
            .NotEmpty().WithMessage("Contract ID is required.");

        RuleFor(x => x.Number)
            .NotEmpty().WithMessage("Contract number is required.")
            .MaximumLength(100).WithMessage("Contract number must not exceed 100 characters.");

        RuleFor(x => x.SystemName)
            .NotEmpty().WithMessage("System name is required.")
            .MaximumLength(200).WithMessage("System name must not exceed 200 characters.");

        RuleFor(x => x.EisLink)
            .MaximumLength(500).WithMessage("EIS link must not exceed 500 characters.")
            .When(x => !string.IsNullOrEmpty(x.EisLink));

        RuleFor(x => x.Kind)
            .IsInEnum().WithMessage("Invalid contract kind.");
    }
}
