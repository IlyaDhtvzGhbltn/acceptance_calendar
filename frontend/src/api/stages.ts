import apiClient from './client';
import type {
  ApiResponse,
  CreateStageRequest,
  StageDetailDto,
  StageDto,
  UpdateStageRequest,
} from './types';

export async function getStagesByContract(contractId: string): Promise<ApiResponse<StageDto[]>> {
  const response = await apiClient.get<ApiResponse<StageDto[]>>(`/api/stages/by-contract/${contractId}`);
  return response.data;
}

export async function getStageById(id: string): Promise<ApiResponse<StageDetailDto>> {
  const response = await apiClient.get<ApiResponse<StageDetailDto>>(`/api/stages/${id}`);
  return response.data;
}

export async function createStage(data: CreateStageRequest): Promise<ApiResponse<StageDto>> {
  const response = await apiClient.post<ApiResponse<StageDto>>('/api/stages', data);
  return response.data;
}

export async function updateStage(id: string, data: UpdateStageRequest): Promise<ApiResponse<StageDto>> {
  const response = await apiClient.put<ApiResponse<StageDto>>(`/api/stages/${id}`, data);
  return response.data;
}

export async function deleteStage(id: string): Promise<ApiResponse<object>> {
  const response = await apiClient.delete<ApiResponse<object>>(`/api/stages/${id}`);
  return response.data;
}
