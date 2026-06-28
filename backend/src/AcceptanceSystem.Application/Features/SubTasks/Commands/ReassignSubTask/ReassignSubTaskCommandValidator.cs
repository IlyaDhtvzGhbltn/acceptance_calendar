using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ReassignSubTask;

public sealed class ReassignSubTaskCommandValidator : AbstractValidator<ReassignSubTaskCommand>
{
    public ReassignSubTaskCommandValidator()
    {
        RuleFor(x => x.SubTaskId).NotEmpty();
        RuleFor(x => x.NewAssigneeId).NotEmpty();
    }
}
