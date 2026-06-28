using AcceptanceSystem.Domain.Enums;
using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.MakeDecision;

public sealed class MakeDecisionCommandValidator : AbstractValidator<MakeDecisionCommand>
{
    public MakeDecisionCommandValidator()
    {
        RuleFor(x => x.SubTaskId).NotEmpty();
        RuleFor(x => x.Comment)
            .NotEmpty()
            .MaximumLength(2000)
            .When(x => !x.IsApproved);
        // Критичность обязательна при вынесении замечания (ставит исполнитель).
        // IsDefined отсекает неопределённые значения enum (например, числовые "0"/"99").
        RuleFor(x => x.Severity)
            .Must(s => Enum.TryParse<SubTaskSeverity>(s, out var severity) && Enum.IsDefined(severity))
            .WithMessage("Severity must be 'Critical' or 'Minor'.")
            .When(x => !x.IsApproved);
    }
}
