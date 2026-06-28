using FluentValidation;

namespace AcceptanceSystem.Application.Features.Stages.Commands.CreateStage;

public sealed class CreateStageCommandValidator : AbstractValidator<CreateStageCommand>
{
    public CreateStageCommandValidator()
    {
        RuleFor(x => x.ContractId)
            .NotEmpty().WithMessage("Contract ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Stage name is required.")
            .MaximumLength(200).WithMessage("Stage name must not exceed 200 characters.");
    }
}
