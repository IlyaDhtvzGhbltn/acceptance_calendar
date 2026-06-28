import apiClient from './client';
import type {
  AddSubTaskRequest,
  AnswerMinorCommentRequest,
  ApiResponse,
  DecideMinorRemediationRequest,
  SaveSubTaskAssignmentsRequest,
  MakeDecisionRequest,
  MakePsiDecisionRequest,
  MySubTaskDto,
  PagedList,
  ReassignSubTaskRequest,
  SubTaskDto,
} from './types';

export async function getSubTasksByTask(taskId: string): Promise<ApiResponse<SubTaskDto[]>> {
  const response = await apiClient.get<ApiResponse<SubTaskDto[]>>(`/api/subtasks/by-task/${taskId}`);
  return response.data;
}

export async function getMySubTasks(params: {
  status?: string;
  page?: number;
  pageSize?: number;
}): Promise<ApiResponse<PagedList<MySubTaskDto>>> {
  const response = await apiClient.get<ApiResponse<PagedList<MySubTaskDto>>>('/api/subtasks/my', { params });
  return response.data;
}

export async function saveSubTaskAssignments(
  taskId: string,
  data: SaveSubTaskAssignmentsRequest,
): Promise<ApiResponse<SubTaskDto[]>> {
  const response = await apiClient.post<ApiResponse<SubTaskDto[]>>(`/api/subtasks/${taskId}/assignments`, data);
  return response.data;
}

export async function makeDecision(id: string, data: MakeDecisionRequest): Promise<ApiResponse<SubTaskDto>> {
  const response = await apiClient.post<ApiResponse<SubTaskDto>>(`/api/subtasks/${id}/decision`, data);
  return response.data;
}

export async function makePsiDecision(id: string, data: MakePsiDecisionRequest): Promise<ApiResponse<SubTaskDto>> {
  const response = await apiClient.post<ApiResponse<SubTaskDto>>(`/api/subtasks/${id}/psi-decision`, data);
  return response.data;
}

export async function answerMinorComment(
  id: string,
  data: AnswerMinorCommentRequest,
): Promise<ApiResponse<SubTaskDto>> {
  const response = await apiClient.post<ApiResponse<SubTaskDto>>(`/api/subtasks/${id}/answer-minor`, data);
  return response.data;
}

export async function confirmMinorResolved(id: string): Promise<ApiResponse<SubTaskDto>> {
  const response = await apiClient.post<ApiResponse<SubTaskDto>>(`/api/subtasks/${id}/confirm-minor`);
  return response.data;
}

export async function decideMinorRemediation(
  id: string,
  data: DecideMinorRemediationRequest,
): Promise<ApiResponse<SubTaskDto>> {
  const response = await apiClient.post<ApiResponse<SubTaskDto>>(`/api/subtasks/${id}/decide-minor`, data);
  return response.data;
}

export async function addSubTask(taskId: string, data: AddSubTaskRequest): Promise<ApiResponse<SubTaskDto>> {
  const response = await apiClient.post<ApiResponse<SubTaskDto>>(`/api/subtasks/${taskId}/add`, data);
  return response.data;
}

export async function reassignSubTask(id: string, data: ReassignSubTaskRequest): Promise<ApiResponse<SubTaskDto>> {
  const response = await apiClient.patch<ApiResponse<SubTaskDto>>(`/api/subtasks/${id}/reassign`, data);
  return response.data;
}

export async function deleteSubTask(id: string): Promise<ApiResponse<null>> {
  const response = await apiClient.delete<ApiResponse<null>>(`/api/subtasks/${id}`);
  return response.data;
}
