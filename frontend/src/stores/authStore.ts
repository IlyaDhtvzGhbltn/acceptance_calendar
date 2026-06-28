import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import * as authApi from '../api/auth';
import { setAuthRef } from '../api/authRef';
import { queryClient } from '../queryClient';
import type { UserDto } from '../api/types';

interface AuthState {
  accessToken: string | null;
  refreshToken: string | null;
  expiresAt: string | null;
  user: UserDto | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (email: string, password: string) => Promise<void>;
  logout: () => void;
  refreshTokens: () => Promise<boolean>;
  fetchUser: () => Promise<void>;
  initialize: () => Promise<void>;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      accessToken: null,
      refreshToken: null,
      expiresAt: null,
      user: null,
      isAuthenticated: false,
      isLoading: true,

      login: async (email: string, password: string) => {
        const response = await authApi.login({ email, password });

        if (!response.success || !response.data) {
          throw response.error;
        }

        set({
          accessToken: response.data.accessToken,
          refreshToken: response.data.refreshToken,
          expiresAt: response.data.expiresAt,
          isAuthenticated: true,
        });

        const meResponse = await authApi.getMe();
        if (!meResponse.success || !meResponse.data) {
          get().logout();
          throw new Error('Failed to load user profile');
        }
        set({ user: meResponse.data });
      },

      logout: () => {
        set({
          accessToken: null,
          refreshToken: null,
          expiresAt: null,
          user: null,
          isAuthenticated: false,
          isLoading: false,
        });
        queryClient.clear();
      },

      refreshTokens: async () => {
        const currentRefreshToken = get().refreshToken;
        if (!currentRefreshToken) {
          get().logout();
          return false;
        }

        try {
          const response = await authApi.refreshToken({
            refreshToken: currentRefreshToken,
          });

          if (!response.success || !response.data) {
            get().logout();
            return false;
          }

          set({
            accessToken: response.data.accessToken,
            refreshToken: response.data.refreshToken,
            expiresAt: response.data.expiresAt,
          });

          return true;
        } catch {
          get().logout();
          return false;
        }
      },

      fetchUser: async () => {
        try {
          const response = await authApi.getMe();
          if (response.success && response.data) {
            set({ user: response.data, isAuthenticated: true });
          } else {
            get().logout();
          }
        } catch {
          get().logout();
        }
      },

      initialize: async () => {
        const { accessToken, refreshToken } = get();

        if (!accessToken && !refreshToken) {
          set({ isLoading: false });
          return;
        }

        try {
          await get().fetchUser();
        } catch {
          if (refreshToken) {
            const refreshed = await get().refreshTokens();
            if (refreshed) {
              await get().fetchUser();
            }
          }
        }

        set({ isLoading: false });
      },
    }),
    {
      name: 'auth-storage',
      partialize: (state) => ({
        accessToken: state.accessToken,
        refreshToken: state.refreshToken,
        expiresAt: state.expiresAt,
      }),
    },
  ),
);

setAuthRef({
  getAccessToken: () => useAuthStore.getState().accessToken,
  refreshTokens: () => useAuthStore.getState().refreshTokens(),
  logout: () => useAuthStore.getState().logout(),
});
