import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  getAttachmentsByOwner,
  getTaskChainFiles,
  uploadAttachment,
  deleteAttachment,
  setAttachmentDocumentType,
  updateAttachment,
} from '../api/attachments';
import type { AttachmentOwnerType, FileKind } from '../api/types';
import { queryKeys } from '../constants/queryKeys';

export function useAttachmentsByOwner(ownerType: AttachmentOwnerType, ownerId: string) {
  return useQuery({
    queryKey: queryKeys.attachments.byOwner(ownerType, ownerId),
    queryFn: () => getAttachmentsByOwner(ownerType, ownerId),
    enabled: !!ownerId,
  });
}

// Лента файлов всей цепочки доработок (вкладка «Файлы» задачи): файлы всех кругов по RootTaskId.
export function useTaskChainFiles(taskId: string) {
  return useQuery({
    queryKey: queryKeys.tasks.chainFiles(taskId),
    queryFn: () => getTaskChainFiles(taskId),
    enabled: !!taskId,
  });
}

export function useUploadAttachment() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      ownerType,
      ownerId,
      file,
      kind,
      documentTypeId,
    }: {
      ownerType: AttachmentOwnerType;
      ownerId: string;
      file: File;
      kind?: FileKind;
      documentTypeId?: string;
    }) => uploadAttachment(ownerType, ownerId, file, kind, documentTypeId),
    onSuccess: (_data, variables) => {
      queryClient.invalidateQueries({
        queryKey: queryKeys.attachments.byOwner(variables.ownerType, variables.ownerId),
      });
      // Файл задачи попадает и в ленту цепочки доработок — обновляем её тоже.
      if (variables.ownerType === 'Task') {
        queryClient.invalidateQueries({
          queryKey: queryKeys.tasks.chainFiles(variables.ownerId),
        });
      }
    },
  });
}

export function useDeleteAttachment() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (params: { id: string; ownerType: AttachmentOwnerType; ownerId: string }) =>
      deleteAttachment(params.id),
    onSuccess: (_data, variables) => {
      queryClient.invalidateQueries({
        queryKey: queryKeys.attachments.byOwner(variables.ownerType, variables.ownerId),
      });
      if (variables.ownerType === 'Task') {
        queryClient.invalidateQueries({
          queryKey: queryKeys.tasks.chainFiles(variables.ownerId),
        });
      }
    },
  });
}

// Типизация файла задачи (МП/Админ): обновляет список файлов задачи и её комплектность.
export function useSetAttachmentDocumentType() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (params: { id: string; taskId: string; documentTypeId: string | null }) =>
      setAttachmentDocumentType(params.id, params.documentTypeId),
    onSuccess: (_data, variables) => {
      queryClient.invalidateQueries({
        queryKey: queryKeys.attachments.byOwner('Task', variables.taskId),
      });
      // Панель «Файлы» читает ленту цепочки — её тоже обновляем после смены типа.
      queryClient.invalidateQueries({
        queryKey: queryKeys.tasks.chainFiles(variables.taskId),
      });
    },
  });
}

// Update an existing attachment with a new file version
export function useUpdateAttachment() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (params: { id: string; file: File; taskId: string }) =>
      updateAttachment(params.id, params.file),
    onSuccess: (_data, variables) => {
      queryClient.invalidateQueries({
        queryKey: queryKeys.tasks.chainFiles(variables.taskId),
      });
    },
  });
}
