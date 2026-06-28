import apiClient from './client';
import type { ApiResponse, ReportDto } from './types';

export async function getReport(
  params: { dateFrom?: string; dateTo?: string },
): Promise<ApiResponse<ReportDto>> {
  const response = await apiClient.get<ApiResponse<ReportDto>>(
    '/api/reports',
    { params },
  );
  return response.data;
}

export async function exportReport(
  params: { dateFrom?: string; dateTo?: string },
): Promise<Blob> {
  const response = await apiClient.get('/api/reports/export', {
    params,
    responseType: 'blob',
  });
  return response.data;
}
