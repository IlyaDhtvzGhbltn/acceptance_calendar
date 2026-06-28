import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import {
  getContracts,
  getContractById,
  getContractFiles,
  createContract,
  updateContract,
  deleteContract,
} from '../api/contracts';
import type { CreateContractRequest, UpdateContractRequest } from '../api/types';
import { queryKeys } from '../constants/queryKeys';

export function useContracts(params?: { status?: string; kind?: string; page?: number; pageSize?: number }) {
  return useQuery({
    queryKey: [...queryKeys.contracts.all, params],
    queryFn: () => getContracts(params ?? {}),
  });
}

export function useContract(id: string) {
  return useQuery({
    queryKey: queryKeys.contracts.detail(id),
    queryFn: () => getContractById(id),
    enabled: !!id,
  });
}

export function useContractFiles(id: string) {
  return useQuery({
    queryKey: queryKeys.contracts.files(id),
    queryFn: () => getContractFiles(id),
    enabled: !!id,
  });
}

export function useCreateContract() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateContractRequest) => createContract(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.contracts.all });
    },
  });
}

export function useUpdateContract() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateContractRequest }) => updateContract(id, data),
    onSuccess: (_data, variables) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.contracts.all });
      queryClient.invalidateQueries({ queryKey: queryKeys.contracts.detail(variables.id) });
    },
  });
}

export function useDeleteContract() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => deleteContract(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.contracts.all });
    },
  });
}
