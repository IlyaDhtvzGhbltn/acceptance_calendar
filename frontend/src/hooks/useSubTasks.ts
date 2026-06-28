import { useQuery, useMutation } from '@tanstack/react-query';
import { getSubTasksByTask, getMySubTasks, saveSubTaskAssignments, makeDecision, makePsiDecision, answerMinorComment, confirmMinorResolved, decideMinorRemediation, addSubTask, reassignSubTask, deleteSubTask } from '../api/subtasks';
import { reviewComments } from '../api/tasks';
import type { AddSubTaskRequest, AnswerMinorCommentRequest, DecideMinorRemediationRequest, SaveSubTaskAssignmentsRequest, MakeDecisionRequest, MakePsiDecisionRequest, ReassignSubTaskRequest, ReviewCommentsRequest } from '../api/types';
import { queryKeys } from '../constants/queryKeys';
import { useInvalidateTaskData } from './useInvalidateTaskData';

export function useSubTasksByTask(taskId: string) {
  return useQuery({
    queryKey: queryKeys.subtasks.byTask(taskId),
    queryFn: () => getSubTasksByTask(taskId),
    enabled: !!taskId,
  });
}

export function useMySubTasks(params?: { status?: string; page?: number; pageSize?: number }) {
  return useQuery({
    queryKey: [...queryKeys.subtasks.my, params],
    queryFn: () => getMySubTasks(params ?? {}),
  });
}

export function useSaveSubTaskAssignments() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ taskId, data }: { taskId: string; data: SaveSubTaskAssignmentsRequest }) =>
      saveSubTaskAssignments(taskId, data),
    onSuccess: invalidate,
  });
}

export function useMakeDecision() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: MakeDecisionRequest }) => makeDecision(id, data),
    onSuccess: invalidate,
  });
}

export function useMakePsiDecision() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: MakePsiDecisionRequest }) => makePsiDecision(id, data),
    onSuccess: invalidate,
  });
}

export function useAnswerMinorComment() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: AnswerMinorCommentRequest }) =>
      answerMinorComment(id, data),
    onSuccess: invalidate,
  });
}

export function useConfirmMinorResolved() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: (id: string) => confirmMinorResolved(id),
    onSuccess: invalidate,
  });
}

export function useDecideMinorRemediation() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: DecideMinorRemediationRequest }) =>
      decideMinorRemediation(id, data),
    onSuccess: invalidate,
  });
}

export function useReviewComments() {
  const invalidate = useInvalidateTaskData();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: ReviewCommentsRequest }) => reviewComments(id, data),
    onSuccess: invalidate,
  });
}

export function useAddSubTask() {
  const invalidate = useInvalidateTaskData();
  return useMutation({
    mutationFn: ({ taskId, data }: { taskId: string; data: AddSubTaskRequest }) =>
      addSubTask(taskId, data),
    onSuccess: invalidate,
  });
}

export function useReassignSubTask() {
  const invalidate = useInvalidateTaskData();
  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: ReassignSubTaskRequest }) =>
      reassignSubTask(id, data),
    onSuccess: invalidate,
  });
}

export function useDeleteSubTask() {
  const invalidate = useInvalidateTaskData();
  return useMutation({
    mutationFn: (id: string) => deleteSubTask(id),
    onSuccess: invalidate,
  });
}
