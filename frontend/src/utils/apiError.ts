import type { AxiosError } from 'axios';
import type { ApiResponse } from '../api/types';

export function getApiErrorMessage(error: unknown, fallback: string): string {
  const axiosError = error as AxiosError<ApiResponse<unknown>>;
  return axiosError?.response?.data?.error?.message || fallback;
}

export function getApiErrorCode(error: unknown): string | undefined {
  const axiosError = error as AxiosError<ApiResponse<unknown>>;
  return axiosError?.response?.data?.error?.code;
}

export function getApiHttpStatus(error: unknown): number | undefined {
  const axiosError = error as AxiosError<ApiResponse<unknown>>;
  return axiosError?.response?.status;
}
