import apiClient from './client';
import type { ApiResponse, GlobalSearchResultDto } from './types';

// Глобальный поиск по контрактам и задачам (видимость по ролям — на сервере).
export async function searchGlobal(q: string): Promise<ApiResponse<GlobalSearchResultDto>> {
  const response = await apiClient.get<ApiResponse<GlobalSearchResultDto>>('/api/search', { params: { q } });
  return response.data;
}
