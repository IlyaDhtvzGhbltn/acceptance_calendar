import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  getTasks,
  getTasksByStage,
  getTaskById,
  getValidationThread,
  getTasksBoard,
  createTask,
  approveTask,
  rejectTask,
  resubmitTask,
  cancelTask,
  updateTaskDates,
  updateDesiredWindow,
  proposePsiDates,
  confirmPsiDates,
  deleteTask,
  activateTasks,
} from '../api/tasks';
import type {
  ApproveTaskRequest,
  CreateTaskRequest,
  ProposePsiDatesRequest,
  RejectTaskRequest,
  ResubmitTaskRequest,
  UpdateDesiredWindowRequest,
  UpdateTaskDatesRequest,
} from '../api/types';
import { queryKeys } from '../constants/queryKeys';
import { useInvalidateTaskData } from './useInvalidateTaskData';

export function useTasks(params?: { status?: string; statusGroup?: string; page?: number; pageSize?: number }) {
  return useQuery({
    queryKey: [...queryKeys.tasks.all, params],
    queryFn: () => getTasks(params ?? {}),
  });
}

export function useTasksByStage(stageId: string) {
  return useQuery({
    queryKey: queryKeys.tasks.byStage(stageId),
    queryFn: () => getTasksByStage(stageId),
    enabled: !!stageId,
  });
}

export function useTask(id: string) {
  return useQuery({
    queryKey: queryKeys.tasks.detail(id),
    queryFn: () => getTaskById(id),
    enabled: !!id,
  });
}

// Тред согласования РП↔МП (вкладка «Валидация»). Видна РП-владельцу/МП/Админу — сервер режет роли.
export function useValidationThread(id: string, enabled = true) {
  return useQuery({
    queryKey: queryKeys.tasks.validationThread(id),
    queryFn: () => getValidationThread(id),
    enabled: enabled && !!id,
  });
}

export function useCreateTask() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: (data: CreateTaskRequest) => createTask(data),
    onSuccess: invalidate,
  });
}

export function useApproveTask() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: ApproveTaskRequest }) => approveTask(id, data),
    onSuccess: invalidate,
  });
}

export function useRejectTask() {
  const queryClient = useQueryClient();
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: RejectTaskRequest }) => rejectTask(id, data),
    onSuccess: (_data, variables) => {
      invalidate();
      // Файлы круга меняют номер итерации — обновляем вкладку «Файлы».
      queryClient.invalidateQueries({ queryKey: queryKeys.attachments.byOwner('Task', variables.id) });
    },
  });
}

export function useResubmitTask() {
  const queryClient = useQueryClient();
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: ResubmitTaskRequest }) => resubmitTask(id, data),
    onSuccess: (_data, variables) => {
      invalidate();
      queryClient.invalidateQueries({ queryKey: queryKeys.attachments.byOwner('Task', variables.id) });
    },
  });
}

export function useCancelTask() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: (id: string) => cancelTask(id),
    onSuccess: invalidate,
  });
}

export function useUpdateTaskDates() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateTaskDatesRequest }) => updateTaskDates(id, data),
    onSuccess: invalidate,
  });
}

export function useUpdateDesiredWindow() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateDesiredWindowRequest }) =>
      updateDesiredWindow(id, data),
    onSuccess: invalidate,
  });
}

export function useProposePsiDates() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: ProposePsiDatesRequest }) => proposePsiDates(id, data),
    onSuccess: invalidate,
  });
}

export function useConfirmPsiDates() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: (id: string) => confirmPsiDates(id),
    onSuccess: invalidate,
  });
}

export function useDeleteTask() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: (id: string) => deleteTask(id),
    onSuccess: invalidate,
  });
}

export function useActivateTasks() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: () => activateTasks(),
    onSuccess: invalidate,
  });
}

export function useTasksBoard() {
  return useQuery({
    queryKey: [...queryKeys.tasks.all, 'board'],
    queryFn: () => getTasksBoard(),
  });
}
