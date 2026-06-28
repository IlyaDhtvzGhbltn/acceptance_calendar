using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.ReviewComments;

public sealed class ReviewCommentsCommandValidator : AbstractValidator<ReviewCommentsCommand>
{
    public ReviewCommentsCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.Verdicts).NotEmpty();

        RuleForEach(x => x.Verdicts).ChildRules(v =>
        {
            v.RuleFor(c => c.SubTaskId).NotEmpty();
            // Снятие замечания требует обязательного обоснования (вето МП).
            v.RuleFor(c => c.DismissalReason)
                .NotEmpty()
                .MaximumLength(2000)
                .When(c => !c.IsLegitimate);
        });
    }
}
