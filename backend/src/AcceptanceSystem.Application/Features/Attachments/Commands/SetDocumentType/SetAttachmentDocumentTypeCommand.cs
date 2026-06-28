using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Attachments.Commands.SetDocumentType;

// Назначение/снятие типа документа из справочника комплектности для файла задачи (МП/Админ).
public sealed record SetAttachmentDocumentTypeCommand(
    Guid AttachmentId,
    Guid? DocumentTypeId) : IRequest<Result<AttachmentDto>>;
