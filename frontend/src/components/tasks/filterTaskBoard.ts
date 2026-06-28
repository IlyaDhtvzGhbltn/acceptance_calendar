import type { TaskBoardColumnDto, TaskBoardItemDto } from '../../api/types';

export interface BoardFilters {
  contract?: string; // contractNumber; пусто = все
  role?: string; // роль подзадачи; пусто = все
  assigneeId?: string; // исполнитель подзадачи; пусто = все
  onlyMine?: boolean; // только карточки, где текущий пользователь — исполнитель подзадачи
}

export interface BoardFilterOptions {
  contracts: string[];
  roles: string[];
  assignees: { id: string; name: string }[];
}

const matchesFilters = (
  task: TaskBoardItemDto,
  filters: BoardFilters,
  currentUserId?: string,
): boolean => {
  if (filters.contract && task.contractNumber !== filters.contract) return false;
  if (filters.role && !task.subTasks.some((st) => st.role === filters.role)) return false;
  if (filters.assigneeId && !task.subTasks.some((st) => st.assigneeId === filters.assigneeId))
    return false;
  if (filters.onlyMine && !(currentUserId && task.subTasks.some((st) => st.assigneeId === currentUserId)))
    return false;
  return true;
};

// Применяет фильтры к карточкам и сворачивает колонки, оставшиеся без задач
// (пустые колонки не показываем — решение по IA канбана).
export function filterBoardColumns(
  columns: TaskBoardColumnDto[],
  filters: BoardFilters,
  currentUserId?: string,
): TaskBoardColumnDto[] {
  return columns
    .map((col) => ({ ...col, tasks: col.tasks.filter((t) => matchesFilters(t, filters, currentUserId)) }))
    .filter((col) => col.tasks.length > 0);
}

// Значения для селектов фильтров — только реально присутствующие в данных
// (у РП подзадач нет → роли/исполнители пусты, и эти фильтры не отрисуются).
export function deriveBoardFilterOptions(columns: TaskBoardColumnDto[]): BoardFilterOptions {
  const contracts = new Set<string>();
  const roles = new Set<string>();
  const assignees = new Map<string, string>();

  for (const col of columns) {
    for (const task of col.tasks) {
      contracts.add(task.contractNumber);
      for (const st of task.subTasks) {
        roles.add(st.role);
        assignees.set(st.assigneeId, st.assigneeName);
      }
    }
  }

  return {
    contracts: [...contracts].sort((a, b) => a.localeCompare(b)),
    roles: [...roles],
    assignees: [...assignees].map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name)),
  };
}
