using FluentValidation;

namespace AcceptanceSystem.Application.Features.Tasks.Commands.ProposePsiDates;

public sealed class ProposePsiDatesCommandValidator : AbstractValidator<ProposePsiDatesCommand>
{
    public ProposePsiDatesCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty().WithMessage("Task ID is required.");

        RuleFor(x => x.PsiStartDate)
            .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Дата начала ПСИ не может быть в прошлом.");

        RuleFor(x => x.PsiEndDate)
            .GreaterThanOrEqualTo(x => x.PsiStartDate)
            .WithMessage("End date must be on or after start date.");
    }
}
