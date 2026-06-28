using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.CreateTask;

public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.StageId)
            .NotEmpty().WithMessage("Stage ID is required.");

        // Даты опциональны при создании: РП их не задаёт, МП/Админ может указать сразу.
        // Если переданы — обе, непрошедшие, конец не раньше начала.
        When(x => x.PlannedStartDate.HasValue || x.PlannedEndDate.HasValue, () =>
        {
            RuleFor(x => x.PlannedStartDate)
                .NotNull().WithMessage("Planned start date is required.")
                .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("Дата начала не может быть в прошлом.");

            RuleFor(x => x.PlannedEndDate)
                .NotNull().WithMessage("Planned end date is required.")
                .GreaterThanOrEqualTo(x => x.PlannedStartDate)
                .WithMessage("End date must be on or after start date.");
        });

        // Окно-пожелание РП опционально; если задано — обе границы, не в прошлом, конец ≥ начала.
        When(x => x.DesiredStartDate.HasValue || x.DesiredEndDate.HasValue, () =>
        {
            RuleFor(x => x.DesiredStartDate)
                .NotNull().WithMessage("Desired start date is required.")
                .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
                .WithMessage("Дата начала пожелания не может быть в прошлом.");

            RuleFor(x => x.DesiredEndDate)
                .NotNull().WithMessage("Desired end date is required.")
                .GreaterThanOrEqualTo(x => x.DesiredStartDate)
                .WithMessage("End date must be on or after start date.");
        });

        // Доработка (ParentTaskId задан): РП обязан описать, что исправлено. Лимит как у Resubmit.
        When(x => x.ParentTaskId.HasValue, () =>
        {
            RuleFor(x => x.Comment)
                .NotEmpty().WithMessage("Rework comment is required.")
                .MaximumLength(2000).WithMessage("Rework comment must not exceed 2000 characters.");
        });
    }
}
