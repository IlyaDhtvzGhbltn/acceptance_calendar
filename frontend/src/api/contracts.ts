import apiClient from './client';
import type {
  ApiResponse,
  ContractDetailDto,
  ContractDto,
  ContractFilesTreeDto,
  CreateContractRequest,
  PagedList,
  UpdateContractRequest,
} from './types';

export async function getContracts(params: {
  status?: string;
  kind?: string;
  page?: number;
  pageSize?: number;
}): Promise<ApiResponse<PagedList<ContractDto>>> {
  const response = await apiClient.get<ApiResponse<PagedList<ContractDto>>>('/api/contracts', { params });
  return response.data;
}

export async function getContractById(id: string): Promise<ApiResponse<ContractDetailDto>> {
  const response = await apiClient.get<ApiResponse<ContractDetailDto>>(`/api/contracts/${id}`);
  return response.data;
}

// Дерево файлов ГК (этапы → цепочки доработок → задачи/подзадачи) для вкладки «Файлы».
export async function getContractFiles(id: string): Promise<ApiResponse<ContractFilesTreeDto>> {
  const response = await apiClient.get<ApiResponse<ContractFilesTreeDto>>(`/api/contracts/${id}/files`);
  return response.data;
}

export async function createContract(data: CreateContractRequest): Promise<ApiResponse<ContractDto>> {
  const response = await apiClient.post<ApiResponse<ContractDto>>('/api/contracts', data);
  return response.data;
}

export async function updateContract(id: string, data: UpdateContractRequest): Promise<ApiResponse<ContractDto>> {
  const response = await apiClient.put<ApiResponse<ContractDto>>(`/api/contracts/${id}`, data);
  return response.data;
}

export async function deleteContract(id: string): Promise<ApiResponse<object>> {
  const response = await apiClient.delete<ApiResponse<object>>(`/api/contracts/${id}`);
  return response.data;
}
