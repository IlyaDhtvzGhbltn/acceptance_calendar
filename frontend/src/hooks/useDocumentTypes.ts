import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getDocumentTypes, createDocumentType, updateDocumentType, deleteDocumentType } from '../api/documentTypes';
import type { CreateDocumentTypeRequest, UpdateDocumentTypeRequest } from '../api/types';
import { queryKeys } from '../constants/queryKeys';

export function useDocumentTypes(enabled: boolean = true) {
  return useQuery({
    queryKey: queryKeys.documentTypes.all,
    queryFn: () => getDocumentTypes(),
    enabled,
  });
}

export function useCreateDocumentType() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateDocumentTypeRequest) => createDocumentType(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.documentTypes.all });
    },
  });
}

export function useUpdateDocumentType() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateDocumentTypeRequest }) => updateDocumentType(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.documentTypes.all });
    },
  });
}

export function useDeleteDocumentType() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => deleteDocumentType(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.documentTypes.all });
    },
  });
}
