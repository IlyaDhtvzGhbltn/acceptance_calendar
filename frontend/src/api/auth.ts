import apiClient from './client';
import type {
  ApiResponse,
  AuthTokens,
  LoginRequest,
  RefreshTokenRequest,
  UpdateProfileRequest,
  UserDto,
} from './types';

export async function login(data: LoginRequest): Promise<ApiResponse<AuthTokens>> {
  const response = await apiClient.post<ApiResponse<AuthTokens>>('/api/auth/login', data);
  return response.data;
}

export async function refreshToken(data: RefreshTokenRequest): Promise<ApiResponse<AuthTokens>> {
  const response = await apiClient.post<ApiResponse<AuthTokens>>('/api/auth/refresh', data);
  return response.data;
}

export async function getMe(): Promise<ApiResponse<UserDto>> {
  const response = await apiClient.get<ApiResponse<UserDto>>('/api/auth/me');
  return response.data;
}

export async function updateMe(data: UpdateProfileRequest): Promise<ApiResponse<UserDto>> {
  const response = await apiClient.put<ApiResponse<UserDto>>('/api/auth/me', data);
  return response.data;
}
