using FluentValidation;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Commands.UpdateDocumentType;

public sealed class UpdateDocumentTypeCommandValidator : AbstractValidator<UpdateDocumentTypeCommand>
{
    public UpdateDocumentTypeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.OrderNumber).GreaterThanOrEqualTo(0);
    }
}
