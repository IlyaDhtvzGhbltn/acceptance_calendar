using FluentValidation;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.SetDocumentType;

public sealed class SetAttachmentDocumentTypeCommandValidator
    : AbstractValidator<SetAttachmentDocumentTypeCommand>
{
    public SetAttachmentDocumentTypeCommandValidator()
    {
        RuleFor(x => x.AttachmentId)
            .NotEmpty().WithMessage("Attachment ID is required.");

        // DocumentTypeId == null — снять тип; заданный должен быть валидным идентификатором.
        RuleFor(x => x.DocumentTypeId)
            .NotEqual(Guid.Empty).When(x => x.DocumentTypeId.HasValue)
            .WithMessage("Document type ID must be a valid identifier or null to clear it.");
    }
}
