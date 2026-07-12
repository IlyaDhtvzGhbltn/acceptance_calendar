import { useEffect, useRef, useCallback } from 'react';
import * as signalR from '@microsoft/signalr';
import { useAuthStore } from '../stores/authStore';

interface DocumentUpdateEvent {
  attachmentId: string;
  updatedByUserId: string;
  updatedByUserName: string;
  timestamp: string;
}

interface EditorJoinedEvent {
  attachmentId: string;
  userId: string;
  userName: string;
  timestamp: string;
}

interface EditorLeftEvent {
  attachmentId: string;
  userId: string;
  userName: string;
  timestamp: string;
}

interface EditorListItem {
  userId: string;
  userName: string;
  joinedAt: string;
}

interface EditorsListUpdatedEvent {
  attachmentId: string;
  editors: EditorListItem[];
  timestamp: string;
}

interface UseEditingRealtimeOptions {
  attachmentId?: string;
  onDocumentUpdated?: (event: DocumentUpdateEvent) => void;
  onEditorJoined?: (event: EditorJoinedEvent) => void;
  onEditorLeft?: (event: EditorLeftEvent) => void;
  onEditorsListUpdated?: (event: EditorsListUpdatedEvent) => void;
}

export function useEditingRealtime({
  attachmentId,
  onDocumentUpdated,
  onEditorJoined,
  onEditorLeft,
  onEditorsListUpdated,
}: UseEditingRealtimeOptions) {
  const connectionRef = useRef<signalR.HubConnection | null>(null);
  const isConnectedRef = useRef(false);

  const accessToken = useAuthStore(state => state.accessToken);

  // Initialize connection
  useEffect(() => {
    if (!attachmentId) {
      return;
    }

    const backendUrl = import.meta.env.VITE_BACKEND_URL || 'http://localhost:5273';
    const hubUrl = `${backendUrl}/hubs/editing`;

    console.log('[useEditingRealtime] Connecting to:', hubUrl);

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, {
        // SignalR requires the token via accessTokenFactory (not headers) for WebSocket transport
        accessTokenFactory: () => accessToken ?? '',
      })
      .withAutomaticReconnect([0, 2000, 10000, 30000])
      .withHubProtocol(new signalR.JsonHubProtocol())
      .configureLogging(signalR.LogLevel.Information)
      .build();

    // Set up event handlers before connecting
    connection.on('DocumentUpdated', (event: DocumentUpdateEvent) => {
      console.log('[useEditingRealtime] DocumentUpdated event:', event);
      onDocumentUpdated?.(event);
    });

    connection.on('EditorJoined', (event: EditorJoinedEvent) => {
      console.log('[useEditingRealtime] EditorJoined event:', event);
      onEditorJoined?.(event);
    });

    connection.on('EditorLeft', (event: EditorLeftEvent) => {
      console.log('[useEditingRealtime] EditorLeft event:', event);
      onEditorLeft?.(event);
    });

    connection.on('EditorsListUpdated', (event: EditorsListUpdatedEvent) => {
      console.log('[useEditingRealtime] EditorsListUpdated event:', event);
      onEditorsListUpdated?.(event);
    });

    connection.onreconnecting((error) => {
      console.warn('[useEditingRealtime] Reconnecting...', error);
      isConnectedRef.current = false;
    });

    connection.onreconnected((connectionId) => {
      console.log('[useEditingRealtime] Reconnected:', connectionId);
      isConnectedRef.current = true;
      // Re-subscribe to document after reconnect
      if (attachmentId) {
        connection.invoke('SubscribeToDocument', attachmentId).catch(err =>
          console.error('[useEditingRealtime] Failed to re-subscribe:', err)
        );
      }
    });

    // Start connection
    connection
      .start()
      .then(() => {
        console.log('[useEditingRealtime] ✓ Connected to SignalR Hub');
        isConnectedRef.current = true;

        // Subscribe to this document
        return connection.invoke('SubscribeToDocument', attachmentId);
      })
      .then(() => {
        console.log('[useEditingRealtime] ✓ Subscribed to document:', attachmentId);
      })
      .catch((err) => {
        console.error('[useEditingRealtime] ✗ Failed to connect/subscribe:', err);
      });

    connectionRef.current = connection;

    // Cleanup
    return () => {
      if (connectionRef.current) {
        // Unsubscribe from document
        connectionRef.current
          .invoke('UnsubscribeFromDocument', attachmentId)
          .then(() => {
            console.log('[useEditingRealtime] Unsubscribed from document:', attachmentId);
          })
          .catch(err => console.warn('[useEditingRealtime] Failed to unsubscribe:', err));

        // Stop connection
        connectionRef.current
          .stop()
          .then(() => {
            console.log('[useEditingRealtime] ✓ Disconnected from SignalR Hub');
          })
          .catch(err => console.error('[useEditingRealtime] Error stopping connection:', err));

        connectionRef.current = null;
        isConnectedRef.current = false;
      }
    };
  }, [attachmentId, accessToken, onDocumentUpdated, onEditorJoined, onEditorLeft]);

  const isConnected = useCallback(() => isConnectedRef.current, []);

  return { isConnected };
}
