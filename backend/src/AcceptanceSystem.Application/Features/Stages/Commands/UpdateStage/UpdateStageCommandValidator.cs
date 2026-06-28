using FluentValidation;

namespace AcceptanceSystem.Application.Features.Stages.Commands.UpdateStage;

public sealed class UpdateStageCommandValidator : AbstractValidator<UpdateStageCommand>
{
    public UpdateStageCommandValidator()
    {
        RuleFor(x => x.StageId)
            .NotEmpty().WithMessage("Stage ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Stage name is required.")
            .MaximumLength(200).WithMessage("Stage name must not exceed 200 characters.");
    }
}
