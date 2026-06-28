import { useQueryClient } from '@tanstack/react-query';
import { queryKeys } from '../constants/queryKeys';

// Единый сброс кэша вокруг жизненного цикла задач/подзадач. Их статусы и даты влияют на календарь,
// дашборды всех ролей и ленту аудита — инвалидируем весь срез разом, чтобы исключить рассинхрон.
export function useInvalidateTaskData() {
  const queryClient = useQueryClient();

  return () => {
    queryClient.invalidateQueries({ queryKey: queryKeys.tasks.all });
    queryClient.invalidateQueries({ queryKey: queryKeys.subtasks.all });
    queryClient.invalidateQueries({ queryKey: queryKeys.calendar.slots });
    queryClient.invalidateQueries({ queryKey: queryKeys.calendar.view });
    queryClient.invalidateQueries({ queryKey: queryKeys.calendar.wishes });
    queryClient.invalidateQueries({ queryKey: queryKeys.calendar.psiWindows });
    queryClient.invalidateQueries({ queryKey: queryKeys.dashboard.all });
    queryClient.invalidateQueries({ queryKey: queryKeys.events.all });
  };
}
