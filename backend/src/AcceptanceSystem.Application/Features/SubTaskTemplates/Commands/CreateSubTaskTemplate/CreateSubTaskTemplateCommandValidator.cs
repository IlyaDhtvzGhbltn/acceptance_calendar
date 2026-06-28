using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.CreateSubTaskTemplate;

public sealed class CreateSubTaskTemplateCommandValidator : AbstractValidator<CreateSubTaskTemplateCommand>
{
    public CreateSubTaskTemplateCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Role).IsInEnum();
    }
}
