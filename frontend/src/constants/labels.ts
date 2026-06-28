import type { UserRole } from '../api/types';
import { status, tone, type Tone } from '../theme/tokens';

export const contractKindLabels: Record<string, string> = {
  Modernization: 'Модернизация',
  Maintenance: 'Сопровождение',
  MaintenanceAdaptive: 'Адаптационное сопровождение',
};

export const contractStatusLabels: Record<string, string> = {
  Open: 'Открыт',
  Closed: 'Закрыт',
};

export const taskStatusLabels: Record<string, string> = {
  PendingValidation: 'Ожидает валидации',
  ValidationRejected: 'Отклонена',
  Approved: 'Ожидает раздачи',
  Validated: 'Валидирована',
  Active: 'Активна',
  CommentsReview: 'Проверка замечаний',
  PsiPendingPlanning: 'ПСИ: планирование дат',
  PsiDatesPendingValidation: 'ПСИ: даты на согласовании',
  PsiScheduled: 'ПСИ назначено',
  Completed: 'Завершена',
  HasComments: 'Есть замечания',
  Cancelled: 'Отменена',
};

export const taskStatusColors: Record<string, string> = {
  PendingValidation: status.amber,
  ValidationRejected: status.red,
  Approved: status.teal,
  Validated: status.blue,
  Active: status.green,
  CommentsReview: status.orange,
  PsiPendingPlanning: status.violet1,
  PsiDatesPendingValidation: status.violet2,
  PsiScheduled: status.violet3,
  Completed: status.doneGrey,
  HasComments: status.rose,
  Cancelled: status.voidGrey,
};

// Трёхоттеночная палитра чипа статуса (фон + текст + точка). Отдельная от taskStatusColors:
// чип светлее, акценты дашборда·календаря·Ганта — темнее. ПСИ кодирует стадию глубиной
// фиолетового (точка темнеет 600→700→800) при общих фоне и тексте — стадия читается без отдельных HUE.
const violetTone = (dot: string): Tone => ({ bg: tone.purple.bg, fg: tone.purple.fg, dot });

export const taskStatusTones: Record<string, Tone> = {
  PendingValidation: tone.gold,
  ValidationRejected: tone.red,
  Approved: tone.cyan,
  Validated: tone.blue,
  Active: tone.green,
  CommentsReview: tone.orange,
  PsiPendingPlanning: violetTone(status.violet1),
  PsiDatesPendingValidation: violetTone(status.violet2),
  PsiScheduled: violetTone(status.violet3),
  Completed: tone.grey,
  HasComments: tone.rose,
  Cancelled: tone.greyMuted,
};

// Цвета-коды секций дашборда (точки/акценты): очереди со статусом синхронны с taskStatusColors
// (точка = чип статуса), остальные секции берут семантический оттенок из status.*.
export const dashboardAccent = {
  validations: taskStatusColors.PendingValidation,
  distribution: taskStatusColors.Approved,
  comments: taskStatusColors.CommentsReview,
  psi: taskStatusColors.PsiPendingPlanning,
  contracts: status.green,
  upcoming: status.blue,
  rejected: status.red,
  minorComments: status.orange,
  subtasks: status.teal,
} as const;

export const subTaskStatusLabels: Record<string, string> = {
  Pending: 'Ожидает',
  Approved: 'Согласовано',
  HasComments: 'Есть замечания',
};

export const subTaskSeverityLabels: Record<string, string> = {
  Critical: 'Критичное',
  Minor: 'Мелкое',
};

export const subTaskSeverityColors: Record<string, string> = {
  Critical: status.red,
  Minor: status.amber,
};

// Жизненный цикл устранения мелкого замечания (приёмка-с-замечаниями).
export const remediationStateLabels: Record<string, string> = {
  Open: 'Ожидает ответа РП',
  AnsweredByRp: 'Ответ дан, ждёт подтверждения',
  Resolved: 'Устранено, ждёт приёмки МП',
  Accepted: 'Принято менеджером',
};

export const remediationStateTones: Record<string, Tone> = {
  Open: tone.orange,
  AnsweredByRp: tone.blue,
  Resolved: tone.cyan,
  Accepted: tone.green,
};

// Единый поток событий (вкладка «История»): вердикты задач/подзадач/ПСИ, системные события
// жизненного цикла и действия (создание/переназначение/удаление подзадач, перенос дат, закрытие).
export const eventOutcomeLabels: Record<string, string> = {
  TaskSubmitted: 'Подана на согласование',
  TaskRejected: 'Отклонена',
  TaskApproved: 'Согласованы даты',
  SubTasksFinalized: 'Подзадачи назначены',
  TaskActivated: 'Активирована',
  TaskCommentsReviewStarted: 'Проверка замечаний',
  TaskCompleted: 'Этап принят',
  TaskSentToRework: 'Отправлена на доработку',
  TaskPsiPlanningStarted: 'Стадия ПСИ',
  PsiReworkCreated: 'Создан допоказ ПСИ',
  PsiDatesProposed: 'Предложены даты ПСИ',
  PsiDatesConfirmed: 'Даты ПСИ согласованы',
  PsiCompleted: 'ПСИ завершено',
  TaskCancelled: 'Отменена',
  // Вердикты подзадач: итог виден на уровне задачи, ПСИ-подзадача отличима по роли MP.
  SubTaskApproved: 'Подзадача согласована',
  CommentRaised: 'Замечание',
  CommentDismissed: 'Замечание снято',
  MinorAnswered: 'Ответ РП на замечание',
  MinorConfirmedResolved: 'Устранение подтверждено',
  MinorRemediationAccepted: 'Устранение принято',
  MinorRemediationRejected: 'Устранение отклонено',
  PsiSubTaskApproved: 'ПСИ: подзадача согласована',
  PsiCommentRaised: 'ПСИ: замечание',
  // События жизненного цикла и действия.
  SubTaskCreated: 'Создана подзадача',
  SubTaskReassigned: 'Сменён исполнитель',
  SubTaskDeleted: 'Удалена подзадача',
  TaskDatesUpdated: 'Изменены даты',
  StageCompleted: 'Этап закрыт',
  ContractClosed: 'ГК закрыт',
};

export const eventOutcomeTones: Record<string, Tone> = {
  TaskSubmitted: tone.gold,
  TaskRejected: tone.red,
  TaskApproved: tone.blue,
  SubTasksFinalized: tone.cyan,
  TaskActivated: tone.green,
  TaskCommentsReviewStarted: tone.orange,
  TaskCompleted: tone.green,
  TaskSentToRework: tone.orange,
  TaskPsiPlanningStarted: tone.purple,
  PsiReworkCreated: tone.orange,
  PsiDatesProposed: tone.purple,
  PsiDatesConfirmed: tone.purple,
  PsiCompleted: tone.green,
  TaskCancelled: tone.greyMuted,
  SubTaskApproved: tone.green,
  CommentRaised: tone.orange,
  CommentDismissed: tone.blue,
  MinorAnswered: tone.blue,
  MinorConfirmedResolved: tone.cyan,
  MinorRemediationAccepted: tone.green,
  MinorRemediationRejected: tone.red,
  PsiSubTaskApproved: tone.green,
  PsiCommentRaised: tone.orange,
  SubTaskCreated: tone.grey,
  SubTaskReassigned: tone.grey,
  SubTaskDeleted: tone.greyMuted,
  TaskDatesUpdated: tone.grey,
  StageCompleted: tone.green,
  ContractClosed: tone.green,
};

export const eventKindLabels: Record<string, string> = {
  Verdict: 'Вердикт',
  Systemic: 'Системное',
  Lifecycle: 'Жизненный цикл',
  Activity: 'Действие',
};

export const subTaskRoleLabels: Record<string, string> = {
  SRE: 'Инженер надёжности',
  Analyst: 'Аналитик',
  ReleaseManager: 'Менеджер релизов',
  MP: 'Менеджер приёмки (ПСИ)',
};

// Цвет тега роли (tinted-чип через tintedTagStyle): Text-оттенок шкалы. HUE разнесены, чтобы
// роли различались, оставаясь одной палитрой. Полный набор; шаблоны используют только исполнителей.
export const roleTagColors: Record<string, string> = {
  RP: status.blue,
  MP: status.violet2,
  SRE: status.orange,
  Analyst: status.teal,
  ReleaseManager: status.amber,
  Admin: status.red,
};

// Лидом («главным») может быть только исполнительская роль.
export const isLeadEligibleRole = (role?: string): boolean =>
  role === 'SRE' || role === 'Analyst' || role === 'ReleaseManager';

export const fileKindLabels: Record<string, string> = {
  TZ: 'Техническое задание',
  PN: 'Пояснительная записка',
};

export const notificationKindLabels: Record<string, string> = {
  TaskCreated: 'Задача создана',
  TaskValidated: 'Задача валидирована',
  TaskRejected: 'Задача отклонена',
  TaskCreatedForRP: 'Создана задача по вашему ГК',
  TaskActivated: 'Задача активирована',
  SubTaskCreated: 'Создана подзадача',
  SubTaskHasComments: 'Замечания по подзадаче',
  TaskCompleted: 'Задача завершена',
  StageClosed: 'Этап закрыт',
  ContractClosed: 'Контракт закрыт',
  TaskDateMoved: 'Даты задачи изменены',
  ReminderT3: 'Напоминание: 3 дня до начала',
  ReminderT1: 'Напоминание: 1 день до начала',
  TaskCancelled: 'Задача отменена',
  TaskResubmitted: 'Задача переотправлена',
  TaskApproved: 'Задача утверждена — назначьте подзадачи',
  SubTaskCommentDismissed: 'Замечание снято менеджером приёмки',
  MinorCommentToFix: 'Этап принят с замечаниями — устраните мелкие',
  MinorCommentResolved: 'Мелкое замечание устранено',
  SubTaskOverdue: 'Подзадача просрочена',
  PsiPlanningRequested: 'Требуется ПСИ — предложите даты',
  PsiDatesProposed: 'Предложены даты ПСИ — согласуйте',
  PsiScheduledNotice: 'ПСИ назначено — проведите испытания',
  MinorCommentAnswered: 'РП ответил на мелкое замечание — подтвердите устранение',
  MinorRemediationPendingDecision: 'Устранение подтверждено — примите или отклоните',
  MinorRemediationRejected: 'Устранение отклонено — доработайте',
  MinorRemediationAccepted: 'Устранение принято — замечание закрыто',
};

export const auditEntityTypeLabels: Record<string, string> = {
  Contract: 'Контракт',
  Stage: 'Этап',
  Task: 'Задача',
  SubTask: 'Подзадача',
};

export const contractStatusTones: Record<string, Tone> = {
  Open: tone.green,
  Closed: tone.grey,
};

export const subTaskStatusColors: Record<string, string> = {
  Pending: status.amber,
  Approved: status.green,
  HasComments: status.rose,
};

export const subTaskStatusTones: Record<string, Tone> = {
  Pending: tone.gold,
  Approved: tone.green,
  HasComments: tone.rose,
};

export const userRoleLabels: Record<string, string> = {
  RP: 'Руководитель проекта',
  MP: 'Менеджер приёмки',
  SRE: 'Инженер надёжности',
  Analyst: 'Аналитик',
  ReleaseManager: 'Менеджер релизов',
  Admin: 'Администратор',
};

interface MenuItem {
  key: string;
  label: string;
  icon: string;
  path: string;
}

export const menuItemsByRole: Record<UserRole, MenuItem[]> = {
  RP: [
    { key: 'dashboard', label: 'Дашборд', icon: 'DashboardOutlined', path: '/dashboard' },
    { key: 'contracts', label: 'Контракты', icon: 'FolderOutlined', path: '/contracts' },
    { key: 'calendar', label: 'Календарь', icon: 'CalendarOutlined', path: '/calendar' },
    { key: 'roadmap', label: 'Дорожная карта', icon: 'ProjectOutlined', path: '/roadmap' },
    { key: 'tasks', label: 'Реестр задач', icon: 'UnorderedListOutlined', path: '/tasks' },
    { key: 'notifications', label: 'Уведомления', icon: 'BellOutlined', path: '/notifications' },
  ],
  MP: [
    { key: 'dashboard', label: 'Дашборд', icon: 'DashboardOutlined', path: '/dashboard' },
    { key: 'contracts', label: 'Контракты', icon: 'FolderOutlined', path: '/contracts' },
    { key: 'calendar', label: 'Календарь', icon: 'CalendarOutlined', path: '/calendar' },
    { key: 'roadmap', label: 'Дорожная карта', icon: 'ProjectOutlined', path: '/roadmap' },
    { key: 'tasks', label: 'Реестр задач', icon: 'UnorderedListOutlined', path: '/tasks' },
    { key: 'validation-queue', label: 'Очередь валидаций', icon: 'AuditOutlined', path: '/validation-queue' },
    { key: 'subtask-templates', label: 'Шаблоны подзадач', icon: 'FileTextOutlined', path: '/subtask-templates' },
    { key: 'document-types', label: 'Справочник документов', icon: 'ProfileOutlined', path: '/document-types' },
    { key: 'notifications', label: 'Уведомления', icon: 'BellOutlined', path: '/notifications' },
    { key: 'reports', label: 'Отчёты', icon: 'BarChartOutlined', path: '/reports' },
  ],
  SRE: [
    { key: 'dashboard', label: 'Дашборд', icon: 'DashboardOutlined', path: '/dashboard' },
    { key: 'calendar', label: 'Календарь', icon: 'CalendarOutlined', path: '/calendar' },
    { key: 'tasks', label: 'Реестр задач', icon: 'UnorderedListOutlined', path: '/tasks' },
    { key: 'my-subtasks', label: 'Мои подзадачи', icon: 'CheckSquareOutlined', path: '/my-subtasks' },
    { key: 'notifications', label: 'Уведомления', icon: 'BellOutlined', path: '/notifications' },
  ],
  Analyst: [
    { key: 'dashboard', label: 'Дашборд', icon: 'DashboardOutlined', path: '/dashboard' },
    { key: 'calendar', label: 'Календарь', icon: 'CalendarOutlined', path: '/calendar' },
    { key: 'tasks', label: 'Реестр задач', icon: 'UnorderedListOutlined', path: '/tasks' },
    { key: 'my-subtasks', label: 'Мои подзадачи', icon: 'CheckSquareOutlined', path: '/my-subtasks' },
    { key: 'notifications', label: 'Уведомления', icon: 'BellOutlined', path: '/notifications' },
  ],
  ReleaseManager: [
    { key: 'dashboard', label: 'Дашборд', icon: 'DashboardOutlined', path: '/dashboard' },
    { key: 'calendar', label: 'Календарь', icon: 'CalendarOutlined', path: '/calendar' },
    { key: 'tasks', label: 'Реестр задач', icon: 'UnorderedListOutlined', path: '/tasks' },
    { key: 'my-subtasks', label: 'Мои подзадачи', icon: 'CheckSquareOutlined', path: '/my-subtasks' },
    { key: 'notifications', label: 'Уведомления', icon: 'BellOutlined', path: '/notifications' },
  ],
  Admin: [
    { key: 'dashboard', label: 'Дашборд', icon: 'DashboardOutlined', path: '/dashboard' },
    { key: 'contracts', label: 'Контракты', icon: 'FolderOutlined', path: '/contracts' },
    { key: 'calendar', label: 'Календарь', icon: 'CalendarOutlined', path: '/calendar' },
    { key: 'roadmap', label: 'Дорожная карта', icon: 'ProjectOutlined', path: '/roadmap' },
    { key: 'tasks', label: 'Реестр задач', icon: 'UnorderedListOutlined', path: '/tasks' },
    { key: 'validation-queue', label: 'Очередь валидаций', icon: 'AuditOutlined', path: '/validation-queue' },
    { key: 'subtask-templates', label: 'Шаблоны подзадач', icon: 'FileTextOutlined', path: '/subtask-templates' },
    { key: 'document-types', label: 'Справочник документов', icon: 'ProfileOutlined', path: '/document-types' },
    { key: 'notifications', label: 'Уведомления', icon: 'BellOutlined', path: '/notifications' },
    { key: 'users', label: 'Пользователи', icon: 'TeamOutlined', path: '/users' },
    { key: 'reports', label: 'Отчёты', icon: 'BarChartOutlined', path: '/reports' },
  ],
};
