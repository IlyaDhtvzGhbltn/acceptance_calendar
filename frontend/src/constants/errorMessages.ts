import { getApiErrorCode, getApiErrorMessage } from '../utils/apiError';

const errorMessages: Record<string, string> = {
  'Task.SlotBlocked': 'Слот заблокирован другой задачей в пределах буфера ±3 рабочих дня',
  'Task.SlotNotWorkingDay': 'Выбранная дата не является рабочим днём',
  'Task.OneActivePerContract': 'По этому контракту уже есть активная задача',
  'Task.CannotModify': 'Нельзя изменить задачу в текущем статусе',
  'Task.InvalidTransition': 'Данный переход статуса не разрешён',
  'Task.NotActive': 'Задача не в статусе Активна',
  'Task.NotInCommentsReview': 'Задача не находится на проверке легитимности замечаний',
  'Task.CommentVerdictsIncomplete': 'Вынесите вердикт по каждому замечанию (подтвердить или снять)',
  'Contract.NumberAlreadyExists': 'Контракт с таким номером уже существует',
  'Contract.HasActiveTasks': 'Нельзя удалить контракт с активными задачами',
  'Contract.AccessDenied': 'Нет доступа к этому контракту',
  'Stage.HasActiveTasks': 'Нельзя удалить этап с активными задачами',
  'Stage.Completed': 'Этап уже завершён',
  'Stage.NotFirstForRP': 'Задачу можно создать только на первом незавершённом этапе. Другой этап доступен МП или администратору.',
  'SubTask.MissingRoles': 'Первый раунд требует подзадачи для каждой роли (Инженер надёжности, Аналитик, Менеджер релизов)',
  'SubTask.AssigneeNotFound': 'Назначенный исполнитель не найден',
  'SubTask.AssigneeRoleMismatch': 'Роль исполнителя не соответствует роли подзадачи',
  'SubTask.NotPending': 'Подзадача не в статусе ожидания',
  'SubTask.RoleLeadMissing': 'Не назначен лид одной из ролей (Инженер надёжности, Аналитик, Менеджер релизов). Назначьте лидов в разделе «Пользователи»',
  'SubTask.NoDefaultTemplates': 'Не настроены дефолтные шаблоны подзадач. Обратитесь к администратору.',
  'SubTask.ScheduleOutsideWindow': 'Период подзадачи должен укладываться в окно задачи.',
  'SubTaskTemplate.IsDefault': 'Шаблоны по умолчанию нельзя удалить',
  'Task.CannotAddSubTask': 'Невозможно добавить подзадачу в текущем статусе задачи',
  'Task.ReworkRequired': 'В этом этапе есть задача с замечаниями. Откройте её и нажмите «Отправить на доработку».',
  'User.EmailAlreadyExists': 'Пользователь с таким email уже существует',
  'User.CannotModifySelf': 'Администратор не может изменить свою роль или деактивировать себя',
  'User.NotFound': 'Пользователь не найден',
  'Auth.InvalidCredentials': 'Неверный email или пароль',
  'Auth.UserDeactivated': 'Учётная запись деактивирована. Обратитесь к администратору.',
  'File.InvalidExtension': 'Недопустимое расширение файла',
  'File.TooLarge': 'Файл превышает лимит 50 МБ',
};

export default errorMessages;

export function getLocalizedError(error: unknown, fallback: string): string {
  const code = getApiErrorCode(error);
  if (code && errorMessages[code]) return errorMessages[code];
  return getApiErrorMessage(error, fallback);
}
