import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getSubTaskTemplates, createSubTaskTemplate, updateSubTaskTemplate, deleteSubTaskTemplate } from '../api/subtaskTemplates';
import type { CreateSubTaskTemplateRequest, UpdateSubTaskTemplateRequest } from '../api/types';
import { queryKeys } from '../constants/queryKeys';

export function useSubTaskTemplates(role?: string, enabled: boolean = true) {
  return useQuery({
    queryKey: [...queryKeys.subtaskTemplates.all, role],
    queryFn: () => getSubTaskTemplates({ role }),
    enabled,
  });
}

export function useCreateTemplate() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateSubTaskTemplateRequest) => createSubTaskTemplate(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.subtaskTemplates.all });
    },
  });
}

export function useUpdateTemplate() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateSubTaskTemplateRequest }) => updateSubTaskTemplate(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.subtaskTemplates.all });
    },
  });
}

export function useDeleteTemplate() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => deleteSubTaskTemplate(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.subtaskTemplates.all });
    },
  });
}
