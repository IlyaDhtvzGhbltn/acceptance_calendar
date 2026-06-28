using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.AddSubTask;

public sealed class AddSubTaskCommandValidator : AbstractValidator<AddSubTaskCommand>
{
    public AddSubTaskCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");

        RuleFor(x => x.AssigneeId)
            .NotEmpty().WithMessage("Assignee ID is required.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(500).WithMessage("Title must not exceed 500 characters.");

        // Начало требует конца (конец без начала допустим — крайний срок); начало не позже конца.
        RuleFor(x => x)
            .Must(x => (x.StartDate is null || x.Deadline is not null)
                && (x.StartDate is null || x.Deadline is null || x.StartDate <= x.Deadline))
            .WithMessage("Subtask start date requires an end date not earlier than it.");
    }
}
