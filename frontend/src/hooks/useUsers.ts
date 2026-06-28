import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { getUsers, getAssignableUsers, createUser, updateUser } from '../api/users';
import type { CreateUserRequest, UpdateUserRequest } from '../api/types';
import { queryKeys } from '../constants/queryKeys';

export function useUsers(params?: { role?: string; page?: number; pageSize?: number; enabled?: boolean }) {
  const { enabled = true, ...queryParams } = params ?? {};
  return useQuery({
    queryKey: [...queryKeys.users.all, queryParams],
    queryFn: () => getUsers(queryParams),
    enabled,
  });
}

export function useAssignableUsers(role?: string, enabled = true) {
  return useQuery({
    queryKey: [...queryKeys.users.all, 'assignable', role],
    queryFn: () => getAssignableUsers(role!),
    enabled: enabled && !!role,
  });
}

export function useCreateUser() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateUserRequest) => createUser(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.users.all });
    },
  });
}

export function useUpdateUser() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateUserRequest }) => updateUser(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.users.all });
    },
  });
}
