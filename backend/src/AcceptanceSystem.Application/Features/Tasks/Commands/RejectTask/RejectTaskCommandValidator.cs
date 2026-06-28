using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.RejectTask;

public sealed class RejectTaskCommandValidator : AbstractValidator<RejectTaskCommand>
{
    public RejectTaskCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");

        RuleFor(x => x.Comment)
            .NotEmpty().WithMessage("Rejection comment is required.")
            .MaximumLength(2000).WithMessage("Rejection comment must not exceed 2000 characters.");
    }
}
