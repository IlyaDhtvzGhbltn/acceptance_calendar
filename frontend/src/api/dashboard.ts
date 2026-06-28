import apiClient from './client';
import type { ApiResponse, DashboardDto } from './types';

export async function getDashboard(): Promise<ApiResponse<DashboardDto>> {
  const response = await apiClient.get<ApiResponse<DashboardDto>>(
    '/api/dashboard',
  );
  return response.data;
}
