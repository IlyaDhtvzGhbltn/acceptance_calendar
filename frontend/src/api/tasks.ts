import apiClient from './client';
import type {
  ActivateTasksResultDto,
  ApiResponse,
  ApproveTaskRequest,
  CreateTaskRequest,
  PagedList,
  ProposePsiDatesRequest,
  RejectTaskRequest,
  ResubmitTaskRequest,
  ReviewCommentsRequest,
  TaskBoardColumnDto,
  TaskDetailDto,
  TaskDto,
  UpdateDesiredWindowRequest,
  UpdateTaskDatesRequest,
  ValidationThreadDto,
} from './types';

export async function getTasks(params: {
  status?: string;
  statusGroup?: string;
  page?: number;
  pageSize?: number;
}): Promise<ApiResponse<PagedList<TaskDto>>> {
  const response = await apiClient.get<ApiResponse<PagedList<TaskDto>>>('/api/tasks', { params });
  return response.data;
}

export async function getTasksByStage(stageId: string): Promise<ApiResponse<TaskDto[]>> {
  const response = await apiClient.get<ApiResponse<TaskDto[]>>(`/api/tasks/by-stage/${stageId}`);
  return response.data;
}

export async function getTaskById(id: string): Promise<ApiResponse<TaskDetailDto>> {
  const response = await apiClient.get<ApiResponse<TaskDetailDto>>(`/api/tasks/${id}`);
  return response.data;
}

export async function getValidationThread(id: string): Promise<ApiResponse<ValidationThreadDto>> {
  const response = await apiClient.get<ApiResponse<ValidationThreadDto>>(`/api/tasks/${id}/validation-thread`);
  return response.data;
}

export async function createTask(data: CreateTaskRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>('/api/tasks', data);
  return response.data;
}

export async function approveTask(id: string, data: ApproveTaskRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>(`/api/tasks/${id}/approve`, data);
  return response.data;
}

export async function rejectTask(id: string, data: RejectTaskRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>(`/api/tasks/${id}/reject`, data);
  return response.data;
}

export async function resubmitTask(id: string, data: ResubmitTaskRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>(`/api/tasks/${id}/resubmit`, data);
  return response.data;
}

export async function cancelTask(id: string): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>(`/api/tasks/${id}/cancel`);
  return response.data;
}

export async function reviewComments(id: string, data: ReviewCommentsRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>(`/api/tasks/${id}/review-comments`, data);
  return response.data;
}

export async function proposePsiDates(id: string, data: ProposePsiDatesRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>(`/api/tasks/${id}/propose-psi-dates`, data);
  return response.data;
}

export async function confirmPsiDates(id: string): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.post<ApiResponse<TaskDto>>(`/api/tasks/${id}/confirm-psi-dates`);
  return response.data;
}

export async function updateTaskDates(id: string, data: UpdateTaskDatesRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.put<ApiResponse<TaskDto>>(`/api/tasks/${id}/dates`, data);
  return response.data;
}

export async function updateDesiredWindow(id: string, data: UpdateDesiredWindowRequest): Promise<ApiResponse<TaskDto>> {
  const response = await apiClient.put<ApiResponse<TaskDto>>(`/api/tasks/${id}/desired-window`, data);
  return response.data;
}

export async function deleteTask(id: string): Promise<ApiResponse<object>> {
  const response = await apiClient.delete<ApiResponse<object>>(`/api/tasks/${id}`);
  return response.data;
}

export async function activateTasks(): Promise<ApiResponse<ActivateTasksResultDto>> {
  const response = await apiClient.post<ApiResponse<ActivateTasksResultDto>>('/api/tasks/activate');
  return response.data;
}

export async function getTasksBoard(): Promise<ApiResponse<TaskBoardColumnDto[]>> {
  const response = await apiClient.get<ApiResponse<TaskBoardColumnDto[]>>('/api/tasks/board');
  return response.data;
}
