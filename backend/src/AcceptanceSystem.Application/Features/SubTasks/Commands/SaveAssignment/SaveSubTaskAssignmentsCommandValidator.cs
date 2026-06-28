using AcceptanceSystem.Domain.Enums;
using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.SaveAssignment;

public sealed class SaveSubTaskAssignmentsCommandValidator
    : AbstractValidator<SaveSubTaskAssignmentsCommand>
{
    public SaveSubTaskAssignmentsCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();

        RuleForEach(x => x.SubTasks).ChildRules(d =>
        {
            d.RuleFor(x => x.AssigneeId).NotEmpty();
            // Текст обязателен лишь для новой подзадачи (Id == null); у существующей он берётся из БД.
            d.RuleFor(x => x.Title)
                .NotEmpty().MaximumLength(500)
                .When(x => x.Id is null);
            // Лента содержит только исполнительские роли — ПСИ-подзадача (MP) сюда не попадает.
            d.RuleFor(x => x.Role)
                .Must(r => r is SubTaskRole.SRE or SubTaskRole.Analyst or SubTaskRole.ReleaseManager)
                .WithMessage("Subtask role must be an executor role.");
            // Начало требует конца (конец без начала допустим — крайний срок); начало не позже конца.
            d.RuleFor(x => x)
                .Must(x => (x.StartDate is null || x.Deadline is not null)
                    && (x.StartDate is null || x.Deadline is null || x.StartDate <= x.Deadline))
                .WithMessage("Subtask start date requires an end date not earlier than it.");
        });
    }
}
