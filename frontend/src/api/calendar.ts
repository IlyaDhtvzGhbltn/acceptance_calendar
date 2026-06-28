import apiClient from './client';
import type { ApiResponse, CalendarTaskDto, ContractDto, DateSlotDto, DesiredWindowDto, PsiWindowDto } from './types';

export async function getCalendarSlots(
  params: { from: string; to: string },
): Promise<ApiResponse<DateSlotDto[]>> {
  const response = await apiClient.get<ApiResponse<DateSlotDto[]>>(
    '/api/calendar/slots',
    { params },
  );
  return response.data;
}

export async function getCalendarView(
  params: { from: string; to: string },
): Promise<ApiResponse<CalendarTaskDto[]>> {
  const response = await apiClient.get<ApiResponse<CalendarTaskDto[]>>(
    '/api/calendar/view',
    { params },
  );
  return response.data;
}

export async function getDesiredWindows(
  params: { from: string; to: string },
): Promise<ApiResponse<DesiredWindowDto[]>> {
  const response = await apiClient.get<ApiResponse<DesiredWindowDto[]>>(
    '/api/calendar/desired-windows',
    { params },
  );
  return response.data;
}

export async function getPsiWindows(
  params: { from: string; to: string },
): Promise<ApiResponse<PsiWindowDto[]>> {
  const response = await apiClient.get<ApiResponse<PsiWindowDto[]>>(
    '/api/calendar/psi-windows',
    { params },
  );
  return response.data;
}

export async function getContractInfoByTask(
  taskId: string,
): Promise<ApiResponse<ContractDto>> {
  const response = await apiClient.get<ApiResponse<ContractDto>>(
    `/api/calendar/contract-info/${taskId}`,
  );
  return response.data;
}
