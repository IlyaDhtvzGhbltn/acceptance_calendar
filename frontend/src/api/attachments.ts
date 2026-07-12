import apiClient from './client';
import type { ApiResponse, AttachmentDto, AttachmentOwnerType, FileKind } from './types';

export async function setAttachmentDocumentType(
  id: string,
  documentTypeId: string | null,
): Promise<ApiResponse<AttachmentDto>> {
  const response = await apiClient.patch<ApiResponse<AttachmentDto>>(
    `/api/attachments/${id}/document-type`,
    { documentTypeId },
  );
  return response.data;
}

const ownerSegments: Record<AttachmentOwnerType, string> = {
  Stage: 'stages',
  Task: 'tasks',
  SubTask: 'subtasks',
};

export async function getAttachmentsByOwner(
  ownerType: AttachmentOwnerType,
  ownerId: string,
): Promise<ApiResponse<AttachmentDto[]>> {
  const response = await apiClient.get<ApiResponse<AttachmentDto[]>>(
    `/api/attachments/${ownerSegments[ownerType]}/${ownerId}`,
  );
  return response.data;
}

// Лента файлов всей цепочки доработок задачи (по RootTaskId): любой круг видит файлы всех задач.
export async function getTaskChainFiles(taskId: string): Promise<ApiResponse<AttachmentDto[]>> {
  const response = await apiClient.get<ApiResponse<AttachmentDto[]>>(
    `/api/tasks/${taskId}/chain-files`,
  );
  return response.data;
}

export async function uploadAttachment(
  ownerType: AttachmentOwnerType,
  ownerId: string,
  file: File,
  kind?: FileKind,
  documentTypeId?: string,
): Promise<ApiResponse<AttachmentDto>> {
  const formData = new FormData();
  formData.append('file', file);
  // Поле kind обязательно для документа этапа и опускается для свободных вложений.
  if (kind) formData.append('kind', kind);
  // Тип документа задачи РП может указать сразу при подаче (версионность группирует по нему).
  if (documentTypeId) formData.append('documentTypeId', documentTypeId);

  const response = await apiClient.post<ApiResponse<AttachmentDto>>(
    `/api/attachments/${ownerSegments[ownerType]}/${ownerId}`,
    formData,
  );
  return response.data;
}

export async function downloadAttachment(id: string): Promise<Blob> {
  const response = await apiClient.get(`/api/attachments/${id}/download`, {
    responseType: 'blob',
  });
  return response.data;
}

// Get attachment metadata (size, updated date) for checking if file was actually saved
export async function getAttachmentInfo(id: string): Promise<{ sizeBytes: number; updatedAt: string }> {
  const response = await apiClient.get<{ sizeBytes: number; updatedAt: string }>(
    `/api/attachments/${id}/info`,
  );
  return response.data;
}

// Wait for OnlyOffice to send save callback
export async function waitForAttachmentSave(id: string): Promise<{ saved: boolean }> {
  const response = await apiClient.post<{ saved: boolean }>(
    `/api/attachments/${id}/wait-for-save`,
  );
  return response.data;
}

// Check if attachment was recently saved by ONLYOFFICE callback
export async function checkAttachmentSaveStatus(id: string): Promise<{ saved: boolean; saveTime: number | null }> {
  const response = await apiClient.get<{ saved: boolean; saveTime: number | null }>(
    `/api/attachments/${id}/check-save`,
  );
  return response.data;
}

export async function deleteAttachment(id: string): Promise<ApiResponse<object>> {
  const response = await apiClient.delete<ApiResponse<object>>(`/api/attachments/${id}`);
  return response.data;
}

// Update an existing attachment with a new file version
export async function updateAttachment(
  id: string,
  file: File,
): Promise<ApiResponse<AttachmentDto>> {
  const formData = new FormData();
  formData.append('file', file);

  const response = await apiClient.patch<ApiResponse<AttachmentDto>>(
    `/api/attachments/${id}`,
    formData,
  );
  return response.data;
}

// --- Collaborative Editing ---

export interface Editor {
  userId: string;
  userName: string;
  joinedAt: string;
}

export interface EditingSession {
  sessionKey: string;
  editors: Editor[];
}

export async function startEditingSession(id: string): Promise<EditingSession> {
  const response = await apiClient.post<EditingSession>(
    `/api/attachments/${id}/editing/start`,
  );
  return response.data;
}

export async function endEditingSession(id: string): Promise<{ success: boolean; editors?: Editor[] }> {
  const response = await apiClient.post<{ success: boolean; editors?: Editor[] }>(
    `/api/attachments/${id}/editing/end`,
  );
  return response.data;
}

export async function getEditorsForAttachment(id: string): Promise<EditingSession> {
  const response = await apiClient.get<EditingSession>(
    `/api/attachments/${id}/editing/editors`,
  );
  return response.data;
}
