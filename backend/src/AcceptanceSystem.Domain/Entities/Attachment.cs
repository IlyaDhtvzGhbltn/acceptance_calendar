using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Domain.Entities;

public class Attachment : BaseEntity
{
    public AttachmentOwnerType OwnerType { get; private set; }
    public Guid OwnerId { get; private set; }
    public FileKind? Kind { get; private set; }
    public int? Version { get; private set; }

    // Тип из справочника комплектности — только для документов задачи; null = свободный файл.
    public Guid? DocumentTypeId { get; private set; }

    // Событие-вердикт (reject/resubmit/decide-minor), в рамках которого приложен файл; null = вне круга.
    public Guid? EventId { get; private set; }

    public string OriginalName { get; private set; } = null!;
    public string StoragePath { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public Guid UploadedById { get; private set; }

    public User UploadedBy { get; private set; } = null!;
    public DocumentType? DocumentType { get; private set; }

    private Attachment() { }

    // Документ этапа: типизирован (ТЗ/ПН) и версионируется.
    public static Attachment CreateStageDocument(
        Guid stageId, FileKind kind, int version,
        string originalName, string storagePath, long sizeBytes, Guid uploadedById)
    {
        if (version <= 0)
            throw new DomainException("Version must be greater than zero.");

        var attachment = CreateBase(
            AttachmentOwnerType.Stage, stageId, originalName, storagePath, sizeBytes, uploadedById);
        attachment.Kind = kind;
        attachment.Version = version;
        return attachment;
    }

    // Свободное вложение задачи или подзадачи: без типа и версии.
    public static Attachment CreateFreeAttachment(
        AttachmentOwnerType ownerType, Guid ownerId,
        string originalName, string storagePath, long sizeBytes, Guid uploadedById)
    {
        if (ownerType == AttachmentOwnerType.Stage)
            throw new DomainException("Stage attachments must be created as typed documents.");

        return CreateBase(ownerType, ownerId, originalName, storagePath, sizeBytes, uploadedById);
    }

    // Типизация документа задачи по справочнику комплектности (назначает МП/Админ); null — снять тип.
    public void SetDocumentType(Guid? documentTypeId)
    {
        if (OwnerType != AttachmentOwnerType.Task)
            throw new DomainException("Document type can be assigned only to task attachments.");

        DocumentTypeId = documentTypeId;
    }

    // Привязка вложения к событию-вердикту (reject/resubmit/decide-minor): файл показывается
    // рядом с кругом в треде из потока событий.
    public void LinkToEvent(Guid eventId)
    {
        if (eventId == Guid.Empty)
            throw new DomainException("AcceptanceEvent is required.");

        EventId = eventId;
    }

    private static Attachment CreateBase(
        AttachmentOwnerType ownerType, Guid ownerId,
        string originalName, string storagePath, long sizeBytes, Guid uploadedById)
    {
        if (ownerId == Guid.Empty)
            throw new DomainException("Owner is required.");

        if (string.IsNullOrWhiteSpace(originalName))
            throw new DomainException("Original file name is required.");

        if (string.IsNullOrWhiteSpace(storagePath))
            throw new DomainException("Storage path is required.");

        if (sizeBytes <= 0)
            throw new DomainException("File size must be greater than zero.");

        if (uploadedById == Guid.Empty)
            throw new DomainException("Uploader is required.");

        return new Attachment
        {
            Id = Guid.NewGuid(),
            OwnerType = ownerType,
            OwnerId = ownerId,
            OriginalName = originalName.Trim(),
            StoragePath = storagePath,
            SizeBytes = sizeBytes,
            UploadedById = uploadedById
        };
    }

    // Update file size after editing (e.g., from ONLYOFFICE callback)
    public void UpdateFileSize(long newSizeBytes)
    {
        if (newSizeBytes <= 0)
            throw new DomainException("File size must be greater than zero.");

        SizeBytes = newSizeBytes;
    }
}
