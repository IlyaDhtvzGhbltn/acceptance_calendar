using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ConfirmPsiDates;

public sealed class ConfirmPsiDatesCommandValidator : AbstractValidator<ConfirmPsiDatesCommand>
{
    public ConfirmPsiDatesCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");
    }
}
