import { useMutation } from '@tanstack/react-query';
import { updateMe } from '../api/auth';
import { useAuthStore } from '../stores/authStore';
import type { UpdateProfileRequest } from '../api/types';

export function useUpdateProfile() {
  const fetchUser = useAuthStore((s) => s.fetchUser);

  return useMutation({
    mutationFn: (data: UpdateProfileRequest) => updateMe(data),
    onSuccess: () => {
      fetchUser();
    },
  });
}
