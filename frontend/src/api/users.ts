import apiClient from './client';
import type {
  ApiResponse,
  AssignableUser,
  CreateUserRequest,
  PagedList,
  UpdateUserRequest,
  UserDto,
} from './types';

export async function getUsers(params: {
  role?: string;
  page?: number;
  pageSize?: number;
}): Promise<ApiResponse<PagedList<UserDto>>> {
  const response = await apiClient.get<ApiResponse<PagedList<UserDto>>>('/api/users', { params });
  return response.data;
}

// Исполнители роли для смены исполнителя подзадачи; в отличие от getUsers доступен лиду.
export async function getAssignableUsers(role: string): Promise<ApiResponse<AssignableUser[]>> {
  const response = await apiClient.get<ApiResponse<AssignableUser[]>>('/api/users/assignable', {
    params: { role },
  });
  return response.data;
}

export async function createUser(data: CreateUserRequest): Promise<ApiResponse<UserDto>> {
  const response = await apiClient.post<ApiResponse<UserDto>>('/api/users', data);
  return response.data;
}

export async function updateUser(id: string, data: UpdateUserRequest): Promise<ApiResponse<UserDto>> {
  const response = await apiClient.put<ApiResponse<UserDto>>(`/api/users/${id}`, data);
  return response.data;
}
