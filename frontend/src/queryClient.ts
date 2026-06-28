import { QueryClient, QueryCache } from '@tanstack/react-query';
import { notifyQueryError } from './utils/queryErrorNotifier';
import { getApiErrorMessage } from './utils/apiError';

export const queryClient = new QueryClient({
  queryCache: new QueryCache({
    // Только фоновые сбои (данные уже показаны): экранную ошибку
    // первичной загрузки покрывает AsyncBoundary — её не дублируем тостом.
    onError: (error, query) => {
      if (query.state.data !== undefined) {
        notifyQueryError(getApiErrorMessage(error, 'Не удалось обновить данные'));
      }
    },
  }),
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});
