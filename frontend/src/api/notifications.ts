import apiClient from './client';
import type { ApiResponse, NotificationDto, PagedList } from './types';

export async function getNotifications(
  params: { page?: number; pageSize?: number; unreadOnly?: boolean },
): Promise<ApiResponse<PagedList<NotificationDto>>> {
  const response = await apiClient.get<ApiResponse<PagedList<NotificationDto>>>(
    '/api/notifications',
    { params },
  );
  return response.data;
}

export async function getUnreadCount(): Promise<ApiResponse<number>> {
  const response = await apiClient.get<ApiResponse<number>>(
    '/api/notifications/unread-count',
  );
  return response.data;
}

export async function markAsRead(id: string): Promise<ApiResponse<object>> {
  const response = await apiClient.post<ApiResponse<object>>(
    `/api/notifications/${id}/read`,
  );
  return response.data;
}

export async function markAllAsRead(): Promise<ApiResponse<object>> {
  const response = await apiClient.post<ApiResponse<object>>(
    '/api/notifications/read-all',
  );
  return response.data;
}
