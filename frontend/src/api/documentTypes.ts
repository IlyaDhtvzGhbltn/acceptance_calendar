import apiClient from './client';
import type {
  ApiResponse,
  CreateDocumentTypeRequest,
  DocumentTypeDto,
  UpdateDocumentTypeRequest,
} from './types';

export async function getDocumentTypes(): Promise<ApiResponse<DocumentTypeDto[]>> {
  const response = await apiClient.get<ApiResponse<DocumentTypeDto[]>>('/api/document-types');
  return response.data;
}

export async function createDocumentType(data: CreateDocumentTypeRequest): Promise<ApiResponse<DocumentTypeDto>> {
  const response = await apiClient.post<ApiResponse<DocumentTypeDto>>('/api/document-types', data);
  return response.data;
}

export async function updateDocumentType(id: string, data: UpdateDocumentTypeRequest): Promise<ApiResponse<DocumentTypeDto>> {
  const response = await apiClient.put<ApiResponse<DocumentTypeDto>>(`/api/document-types/${id}`, data);
  return response.data;
}

export async function deleteDocumentType(id: string): Promise<ApiResponse<object>> {
  const response = await apiClient.delete<ApiResponse<object>>(`/api/document-types/${id}`);
  return response.data;
}
