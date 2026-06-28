import apiClient from './client';
import type {
  ApiResponse,
  CreateSubTaskTemplateRequest,
  SubTaskTemplateDto,
  UpdateSubTaskTemplateRequest,
} from './types';

export async function getSubTaskTemplates(params: {
  role?: string;
}): Promise<ApiResponse<SubTaskTemplateDto[]>> {
  const response = await apiClient.get<ApiResponse<SubTaskTemplateDto[]>>('/api/subtask-templates', { params });
  return response.data;
}

export async function createSubTaskTemplate(data: CreateSubTaskTemplateRequest): Promise<ApiResponse<SubTaskTemplateDto>> {
  const response = await apiClient.post<ApiResponse<SubTaskTemplateDto>>('/api/subtask-templates', data);
  return response.data;
}

export async function updateSubTaskTemplate(id: string, data: UpdateSubTaskTemplateRequest): Promise<ApiResponse<SubTaskTemplateDto>> {
  const response = await apiClient.put<ApiResponse<SubTaskTemplateDto>>(`/api/subtask-templates/${id}`, data);
  return response.data;
}

export async function deleteSubTaskTemplate(id: string): Promise<ApiResponse<object>> {
  const response = await apiClient.delete<ApiResponse<object>>(`/api/subtask-templates/${id}`);
  return response.data;
}
