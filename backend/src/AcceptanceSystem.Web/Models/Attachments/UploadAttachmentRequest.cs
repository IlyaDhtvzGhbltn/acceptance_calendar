using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.Attachments;

public sealed record UploadAttachmentRequest(IFormFile File, FileKind? Kind, Guid? DocumentTypeId);
