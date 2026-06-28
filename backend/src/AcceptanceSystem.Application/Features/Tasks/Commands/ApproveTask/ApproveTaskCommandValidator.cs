using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ApproveTask;

public sealed class ApproveTaskCommandValidator : AbstractValidator<ApproveTaskCommand>
{
    public ApproveTaskCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");

        RuleFor(x => x.PlannedStartDate)
            .NotEqual(default(DateOnly)).WithMessage("Planned start date is required.")
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Дата начала не может быть в прошлом.");

        RuleFor(x => x.PlannedEndDate)
            .NotEqual(default(DateOnly)).WithMessage("Planned end date is required.")
            .GreaterThanOrEqualTo(x => x.PlannedStartDate)
            .WithMessage("End date must be on or after start date.");
    }
}
