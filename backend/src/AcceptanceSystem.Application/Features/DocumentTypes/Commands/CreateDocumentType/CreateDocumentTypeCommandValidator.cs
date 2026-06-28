using FluentValidation;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Commands.CreateDocumentType;

public sealed class CreateDocumentTypeCommandValidator : AbstractValidator<CreateDocumentTypeCommand>
{
    public CreateDocumentTypeCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.OrderNumber).GreaterThanOrEqualTo(0);
    }
}
