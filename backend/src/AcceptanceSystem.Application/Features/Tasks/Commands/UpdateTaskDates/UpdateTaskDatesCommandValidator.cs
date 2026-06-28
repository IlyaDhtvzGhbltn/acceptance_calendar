using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.UpdateTaskDates;

public sealed class UpdateTaskDatesCommandValidator : AbstractValidator<UpdateTaskDatesCommand>
{
    public UpdateTaskDatesCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");

        RuleFor(x => x.NewStartDate)
            .NotEqual(default(DateOnly)).WithMessage("New start date is required.");

        RuleFor(x => x.NewEndDate)
            .NotEqual(default(DateOnly)).WithMessage("New end date is required.")
            .GreaterThanOrEqualTo(x => x.NewStartDate)
            .WithMessage("End date must be on or after start date.");
    }
}
