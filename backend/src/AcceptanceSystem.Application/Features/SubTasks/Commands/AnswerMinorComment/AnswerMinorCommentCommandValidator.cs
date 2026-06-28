using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTasks.Commands.AnswerMinorComment;

public sealed class AnswerMinorCommentCommandValidator : AbstractValidator<AnswerMinorCommentCommand>
{
    public AnswerMinorCommentCommandValidator()
    {
        RuleFor(x => x.SubTaskId).NotEmpty();
        RuleFor(x => x.Response).NotEmpty().MaximumLength(2000);
    }
}
