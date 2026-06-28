using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Enums;
using FluentValidation;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.Upload;

public sealed class UploadAttachmentCommandValidator : AbstractValidator<UploadAttachmentCommand>
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".docx", ".doc", ".xlsx", ".xls", ".png", ".jpg", ".jpeg"
    };

    public UploadAttachmentCommandValidator()
    {
        RuleFor(x => x.OwnerType)
            .IsInEnum().WithMessage("Invalid attachment owner type.");

        RuleFor(x => x.OwnerId)
            .NotEmpty().WithMessage("Owner ID is required.");

        // Документ этапа обязан иметь тип; свободные вложения задач/подзадач — без типа.
        RuleFor(x => x.Kind)
            .NotNull().IsInEnum()
            .When(x => x.OwnerType == AttachmentOwnerType.Stage)
            .WithMessage("Document kind is required for stage documents.");

        RuleFor(x => x.Kind)
            .Null()
            .When(x => x.OwnerType != AttachmentOwnerType.Stage)
            .WithMessage("Task and subtask attachments must not have a document kind.");

        // Тип документа из справочника комплектности можно указать только для вложений задачи.
        RuleFor(x => x.DocumentTypeId)
            .Null()
            .When(x => x.OwnerType != AttachmentOwnerType.Task)
            .WithMessage("Document type can be assigned only to task attachments.");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("File name is required.")
            .Must(HasAllowedExtension).WithMessage("File extension is not allowed. Allowed: pdf, docx, doc, xlsx, xls, png, jpg, jpeg.");

        RuleFor(x => x.FileSize)
            .GreaterThan(0).WithMessage("File cannot be empty.")
            .LessThanOrEqualTo(AttachmentLimits.MaxFileSizeBytes)
            .WithMessage($"File exceeds the {AttachmentLimits.MaxFileSizeBytes / (1024 * 1024)}MB size limit.");

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File content is required.");
    }

    private static bool HasAllowedExtension(string fileName) =>
        !string.IsNullOrWhiteSpace(fileName) &&
        AllowedExtensions.Contains(Path.GetExtension(fileName));
}
