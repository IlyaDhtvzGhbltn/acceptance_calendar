using FluentValidation;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.UpdateSubTaskTemplate;

public sealed class UpdateSubTaskTemplateCommandValidator : AbstractValidator<UpdateSubTaskTemplateCommand>
{
    public UpdateSubTaskTemplateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(500);
    }
}
