import apiClient from './client';
import type { ApiResponse, RoadmapDto } from './types';

export async function getRoadmap(): Promise<ApiResponse<RoadmapDto>> {
  const response = await apiClient.get<ApiResponse<RoadmapDto>>('/api/roadmap');
  return response.data;
}
