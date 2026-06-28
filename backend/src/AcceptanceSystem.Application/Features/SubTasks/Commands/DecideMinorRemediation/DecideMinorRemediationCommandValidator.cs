using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.DecideMinorRemediation;

public sealed class DecideMinorRemediationCommandValidator : AbstractValidator<DecideMinorRemediationCommand>
{
    public DecideMinorRemediationCommandValidator()
    {
        RuleFor(x => x.SubTaskId).NotEmpty();

        // Причина обязательна только при отклонении устранения.
        RuleFor(x => x.RejectionReason)
            .NotEmpty()
            .MaximumLength(2000)
            .When(x => !x.IsAccepted);
    }
}
