namespace AcceptanceSystem.Domain.Entities;

/// <summary>
/// Represents an active collaborative editing session for a document.
/// Multiple users can have editing sessions for the same attachment simultaneously.
/// All editors of the same document use the same SessionKey for OnlyOffice.
/// </summary>
public class EditingSession
{
    public Guid Id { get; set; }
    
    /// <summary>
    /// The attachment being edited
    /// </summary>
    public Guid AttachmentId { get; set; }
    public Attachment? Attachment { get; set; }
    
    /// <summary>
    /// The user editing this document
    /// </summary>
    public Guid UserId { get; set; }
    public User? User { get; set; }
    
    /// <summary>
    /// User's name at the time session was created (snapshot)
    /// </summary>
    public required string UserName { get; set; }
    
    /// <summary>
    /// When the editing session started
    /// </summary>
    public DateTime StartedAt { get; set; }
    
    /// <summary>
    /// Unique key for all editors of THIS document in THIS editing session.
    /// Format: "attachment-{AttachmentId}-session-{timestamp}"
    /// All editors of the same attachment use the SAME key!
    /// </summary>
    public required string SessionKey { get; set; }
    
    /// <summary>
    /// Used for last-write-wins conflict resolution
    /// </summary>
    public DateTime LastActivityAt { get; set; }
}
