import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getStagesByContract, getStageById, createStage, updateStage, deleteStage } from '../api/stages';
import type { CreateStageRequest, UpdateStageRequest } from '../api/types';
import { queryKeys } from '../constants/queryKeys';

export function useStagesByContract(contractId: string) {
  return useQuery({
    queryKey: queryKeys.stages.byContract(contractId),
    queryFn: () => getStagesByContract(contractId),
    enabled: !!contractId,
  });
}

export function useStage(id: string) {
  return useQuery({
    queryKey: queryKeys.stages.detail(id),
    queryFn: () => getStageById(id),
    enabled: !!id,
  });
}

function useInvalidateStages() {
  const queryClient = useQueryClient();

  return () => {
    queryClient.invalidateQueries({ queryKey: ['stages'] });
    queryClient.invalidateQueries({ queryKey: queryKeys.contracts.all });
  };
}

export function useCreateStage() {
  const invalidate = useInvalidateStages();

  return useMutation({
    mutationFn: (data: CreateStageRequest) => createStage(data),
    onSuccess: invalidate,
  });
}

export function useUpdateStage() {
  const invalidate = useInvalidateStages();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateStageRequest }) => updateStage(id, data),
    onSuccess: invalidate,
  });
}

export function useDeleteStage() {
  const invalidate = useInvalidateStages();

  return useMutation({
    mutationFn: (id: string) => deleteStage(id),
    onSuccess: invalidate,
  });
}
