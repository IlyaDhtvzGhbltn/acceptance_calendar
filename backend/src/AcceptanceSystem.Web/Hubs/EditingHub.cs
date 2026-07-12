using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AcceptanceSystem.Web.Hubs;

/// <summary>
/// SignalR Hub for real-time collaborative editing notifications
/// </summary>
[Authorize]
public class EditingHub : Hub
{
    private static readonly Dictionary<string, HashSet<string>> DocumentSubscriptions = new();
    private static readonly object SubscriptionLock = new();

    /// <summary>
    /// Subscribe to real-time updates for a specific document
    /// </summary>
    public async Task SubscribeToDocument(string attachmentId)
    {
        if (string.IsNullOrEmpty(attachmentId))
            return;

        lock (SubscriptionLock)
        {
            if (!DocumentSubscriptions.ContainsKey(attachmentId))
            {
                DocumentSubscriptions[attachmentId] = new HashSet<string>();
            }
            DocumentSubscriptions[attachmentId].Add(Context.ConnectionId);
        }

        // Add to group for easy broadcasting
        await Groups.AddToGroupAsync(Context.ConnectionId, $"document-{attachmentId}");
        
        Console.WriteLine($"[EditingHub] User {Context.ConnectionId} subscribed to document {attachmentId}");
    }

    /// <summary>
    /// Unsubscribe from document updates
    /// </summary>
    public async Task UnsubscribeFromDocument(string attachmentId)
    {
        if (string.IsNullOrEmpty(attachmentId))
            return;

        lock (SubscriptionLock)
        {
            if (DocumentSubscriptions.ContainsKey(attachmentId))
            {
                DocumentSubscriptions[attachmentId].Remove(Context.ConnectionId);
                if (DocumentSubscriptions[attachmentId].Count == 0)
                {
                    DocumentSubscriptions.Remove(attachmentId);
                }
            }
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"document-{attachmentId}");
        
        Console.WriteLine($"[EditingHub] User {Context.ConnectionId} unsubscribed from document {attachmentId}");
    }

    /// <summary>
    /// Called when a document is updated (from backend when callback is received)
    /// Notifies all subscribers that they need to reload the document
    /// </summary>
    public async Task NotifyDocumentUpdated(string attachmentId, string updatedByUserId, string updatedByUserName)
    {
        if (string.IsNullOrEmpty(attachmentId))
            return;

        // Broadcast to all subscribers of this document (except the one who edited it)
        await Clients.Group($"document-{attachmentId}")
            .SendAsync("DocumentUpdated", new
            {
                attachmentId = attachmentId,
                updatedByUserId = updatedByUserId,
                updatedByUserName = updatedByUserName,
                timestamp = DateTime.UtcNow
            });

        Console.WriteLine($"[EditingHub] Document {attachmentId} updated by {updatedByUserName}");
    }

    /// <summary>
    /// Notify subscribers about editor list change
    /// </summary>
    public async Task NotifyEditorsChanged(string attachmentId, List<(Guid userId, string userName)> editors)
    {
        if (string.IsNullOrEmpty(attachmentId))
            return;

        await Clients.Group($"document-{attachmentId}")
            .SendAsync("EditorsChanged", new
            {
                attachmentId = attachmentId,
                editors = editors.Select(e => new { userId = e.userId, userName = e.userName }).ToList()
            });

        Console.WriteLine($"[EditingHub] Editors for {attachmentId} changed");
    }

    /// <summary>
    /// User joined editing session
    /// </summary>
    public async Task NotifyEditorJoined(string attachmentId, Guid userId, string userName)
    {
        await Clients.Group($"document-{attachmentId}")
            .SendAsync("EditorJoined", new
            {
                attachmentId = attachmentId,
                userId = userId,
                userName = userName,
                timestamp = DateTime.UtcNow
            });

        Console.WriteLine($"[EditingHub] Editor {userName} joined {attachmentId}");
    }

    /// <summary>
    /// User left editing session
    /// </summary>
    public async Task NotifyEditorLeft(string attachmentId, Guid userId, string userName)
    {
        await Clients.Group($"document-{attachmentId}")
            .SendAsync("EditorLeft", new
            {
                attachmentId = attachmentId,
                userId = userId,
                userName = userName,
                timestamp = DateTime.UtcNow
            });

        Console.WriteLine($"[EditingHub] Editor {userName} left {attachmentId}");
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Console.WriteLine($"[EditingHub] User {Context.ConnectionId} disconnected");
        
        // Clean up subscriptions
        var documentsToClean = new List<string>();
        lock (SubscriptionLock)
        {
            foreach (var kvp in DocumentSubscriptions)
            {
                kvp.Value.Remove(Context.ConnectionId);
                if (kvp.Value.Count == 0)
                {
                    documentsToClean.Add(kvp.Key);
                }
            }
            
            foreach (var doc in documentsToClean)
            {
                DocumentSubscriptions.Remove(doc);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }
}
