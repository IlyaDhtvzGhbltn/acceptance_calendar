using AcceptanceSystem.Domain.Enums;
using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.MakePsiDecision;

public sealed class MakePsiDecisionCommandValidator : AbstractValidator<MakePsiDecisionCommand>
{
    public MakePsiDecisionCommandValidator()
    {
        RuleFor(x => x.SubTaskId).NotEmpty();

        RuleFor(x => x.Comment)
            .NotEmpty()
            .MaximumLength(2000)
            .When(x => !x.IsApproved);

        // Критичность обязательна при замечании: Critical → допоказ, Minor → приёмка-с-замечаниями.
        // IsDefined отсекает неопределённые значения enum («0»/«99») — иначе подзадача с битой критичностью.
        RuleFor(x => x.Severity)
            .Must(s => Enum.TryParse<SubTaskSeverity>(s, out var severity) && Enum.IsDefined(severity))
            .WithMessage("Severity must be 'Critical' or 'Minor'.")
            .When(x => !x.IsApproved);

        RuleFor(x => x.RecordLink)
            .MaximumLength(2000);
    }
}
