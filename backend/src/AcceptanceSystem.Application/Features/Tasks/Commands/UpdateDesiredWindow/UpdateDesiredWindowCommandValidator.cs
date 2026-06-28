using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.UpdateDesiredWindow;

public sealed class UpdateDesiredWindowCommandValidator : AbstractValidator<UpdateDesiredWindowCommand>
{
    public UpdateDesiredWindowCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");

        // Окно опционально (обе null = очистка). Если задано — обе границы, не в прошлом, конец ≥ начала.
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
    }
}
