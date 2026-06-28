using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ConfirmMinorResolved;

public sealed class ConfirmMinorResolvedCommandValidator : AbstractValidator<ConfirmMinorResolvedCommand>
{
    public ConfirmMinorResolvedCommandValidator()
    {
        RuleFor(x => x.SubTaskId).NotEmpty();
    }
}
