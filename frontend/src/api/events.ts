import apiClient from './client';
import type { ApiResponse, EventDto, PagedList } from './types';

export async function getEvents(
  params: {
    targetType?: string;
    targetId?: string;
    page?: number;
    pageSize?: number;
  },
): Promise<ApiResponse<PagedList<EventDto>>> {
  const response = await apiClient.get<ApiResponse<PagedList<EventDto>>>(
    '/api/events',
    { params },
  );
  return response.data;
}

export async function getContractEvents(
  contractId: string,
  params: { page?: number; pageSize?: number },
): Promise<ApiResponse<PagedList<EventDto>>> {
  const response = await apiClient.get<ApiResponse<PagedList<EventDto>>>(
    `/api/events/contract/${contractId}`,
    { params },
  );
  return response.data;
}
