import { useQuery, keepPreviousData } from '@tanstack/react-query';
import { searchGlobal } from '../api/search';
import { queryKeys } from '../constants/queryKeys';

// Поиск включается от 2 символов; пустой/короткий запрос не ходит на сервер (см. guard в хендлере).
// keepPreviousData — пока грузится новый запрос, в палитре остаются прежние результаты (без мигания спиннером).
export function useGlobalSearch(term: string) {
  const q = term.trim();
  return useQuery({
    queryKey: queryKeys.search.query(q),
    queryFn: () => searchGlobal(q),
    enabled: q.length >= 2,
    placeholderData: keepPreviousData,
    staleTime: 30_000,
  });
}
