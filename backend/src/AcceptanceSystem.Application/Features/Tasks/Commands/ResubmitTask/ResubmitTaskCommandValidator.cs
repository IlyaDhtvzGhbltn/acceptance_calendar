using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ResubmitTask;

public sealed class ResubmitTaskCommandValidator : AbstractValidator<ResubmitTaskCommand>
{
    public ResubmitTaskCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");

        RuleFor(x => x.Comment)
            .NotEmpty().WithMessage("Resubmit comment is required.")
            .MaximumLength(2000).WithMessage("Resubmit comment must not exceed 2000 characters.");
    }
}
