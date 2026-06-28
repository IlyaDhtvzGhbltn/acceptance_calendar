using FluentValidation;

namespace AcceptanceSystem.Application.Features.Contracts.Commands.CreateContract;

public sealed class CreateContractCommandValidator : AbstractValidator<CreateContractCommand>
{
    public CreateContractCommandValidator()
    {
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

        RuleFor(x => x.Stages)
            .NotEmpty().WithMessage("At least one stage is required.");

        RuleForEach(x => x.Stages).ChildRules(stage =>
        {
            stage.RuleFor(s => s.Name)
                .NotEmpty().WithMessage("Stage name is required.")
                .MaximumLength(200).WithMessage("Stage name must not exceed 200 characters.");
        });
    }
}
