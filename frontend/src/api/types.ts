// --- Общие обёртки ---

export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  error: ApiError | null;
  timestamp: string;
}

export interface ApiError {
  code: string;
  message: string;
  details: Record<string, string[]> | null;
}

export interface PagedList<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

// --- Перечисления ---

export type UserRole = 'RP' | 'MP' | 'SRE' | 'Analyst' | 'ReleaseManager' | 'Admin';
export type ContractKind = 'Modernization' | 'Maintenance' | 'MaintenanceAdaptive';
export type TaskStatus = 'PendingValidation' | 'ValidationRejected' | 'Approved' | 'Validated' | 'Active' | 'CommentsReview' | 'PsiPendingPlanning' | 'PsiDatesPendingValidation' | 'PsiScheduled' | 'Completed' | 'HasComments' | 'Cancelled';
export type SubTaskRole = 'SRE' | 'Analyst' | 'ReleaseManager' | 'MP';
export type SubTaskSeverity = 'Critical' | 'Minor';
export type FileKind = 'TZ' | 'PN';
export type AttachmentOwnerType = 'Stage' | 'Task' | 'SubTask';
export type DateSlotStatus = 'Free' | 'Blocked' | 'Booked' | 'Weekend' | 'Holiday';

// --- Авторизация ---

export interface AuthTokens {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}

export interface UpdateProfileRequest {
  fullName: string;
  email: string;
}

// --- Пользователи ---

export interface UserDto {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  isLead: boolean;
  createdAt: string;
}

// Лёгкий список исполнителей роли для смены исполнителя подзадачи (доступен лиду).
export interface AssignableUser {
  id: string;
  fullName: string;
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: UserRole;
  isLead?: boolean;
}

export interface UpdateUserRequest {
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  isLead?: boolean;
}

// --- Контракты ---

export interface ContractDto {
  id: string;
  number: string;
  eisLink: string | null;
  systemName: string;
  kind: string;
  status: string;
  ownerName: string;
  stagesCount: number;
  createdAt: string;
}

export interface ContractDetailDto {
  id: string;
  number: string;
  eisLink: string | null;
  systemName: string;
  kind: string;
  status: string;
  ownerId: string;
  ownerName: string;
  stages: StageDto[];
  createdAt: string;
}

export interface CreateContractStageItem {
  name: string;
  plannedDate: string | null;
}

export interface CreateContractRequest {
  number: string;
  eisLink: string | null;
  systemName: string;
  kind: ContractKind;
  stages: CreateContractStageItem[];
}

export interface UpdateContractRequest {
  number: string;
  eisLink: string | null;
  systemName: string;
  kind: ContractKind;
}

// --- Этапы ---

export interface StageDto {
  id: string;
  contractId: string;
  orderNumber: number;
  name: string;
  plannedDate: string | null;
  isCompleted: boolean;
  createdAt: string;
  openMinorCommentsCount: number;
}

export interface StageDetailDto {
  id: string;
  contractId: string;
  contractOwnerId: string;
  contractNumber: string;
  systemName: string;
  orderNumber: number;
  name: string;
  plannedDate: string | null;
  isCompleted: boolean;
  createdAt: string;
}

export interface CreateStageRequest {
  contractId: string;
  name: string;
  plannedDate: string | null;
}

export interface UpdateStageRequest {
  name: string;
  plannedDate: string | null;
}

// --- Задачи ---

export interface TaskDto {
  id: string;
  stageId: string;
  contractId: string;
  contractNumber: string;
  systemName: string;
  stageName: string;
  plannedStartDate: string | null;
  plannedEndDate: string | null;
  desiredStartDate: string | null;
  desiredEndDate: string | null;
  actualEndDate: string | null;
  isFinalDate: boolean;
  status: string;
  rejectionComment: string | null;
  createdById: string;
  createdByName: string;
  validatedByName: string | null;
  validatedAt: string | null;
  parentTaskId: string | null;
  rootTaskId: string;
  createdAt: string;
  isAssignedToMe: boolean;
  // Стадия ПСИ: даты-пожелание (не блокируют слоты), признак круга-допоказа, ссылка на запись.
  psiStartDate: string | null;
  psiEndDate: string | null;
  isPsiRound: boolean;
  psiRecordLink: string | null;
}

export interface TaskChainItemDto {
  taskId: string;
  reworkNumber: number;
  reworkLabel: string;
  status: string;
  plannedStartDate: string | null;
  plannedEndDate: string | null;
  createdAt: string;
  isCurrent: boolean;
}

export interface TaskDetailDto extends TaskDto {
  contractKind: string;
  contractOwnerId: string;
  childTaskId: string | null;
  subTasks: SubTaskDto[] | null;
  comments: TaskCommentDto[] | null;
  // Исполнитель ПСИ-подзадачи (валидатор задачи) — фронт показывает «Решение по ПСИ» ему.
  validatedById: string | null;
  // Активная цепочка доработок (пусто для одиночной задачи).
  chain: TaskChainItemDto[];
}

export interface TaskCommentDto {
  role: string;
  assigneeName: string;
  comment: string;
  // Приёмка-с-замечаниями: РП отвечает на мелкие из вкладки «Информация».
  subTaskId: string;
  severity: string | null;
  remediationState: string | null;
  remediationResponse: string | null;
}

export interface ActivateTasksResultDto {
  activatedCount: number;
  taskIds: string[];
}

export interface TaskBoardColumnDto {
  status: string;
  statusLabel: string;
  tasks: TaskBoardItemDto[];
}

export interface TaskBoardItemDto {
  id: string;
  contractNumber: string;
  systemName: string;
  stageName: string;
  plannedStartDate: string | null;
  plannedEndDate: string | null;
  status: string;
  createdByName: string;
  parentTaskId: string | null;
  isAssignedToMe: boolean;
  subTasks: SubTaskSummaryDto[];
}

export interface SubTaskSummaryDto {
  id: string;
  role: string;
  assigneeName: string;
  status: string;
  comment: string | null;
  assigneeId: string;
}

export interface CreateTaskRequest {
  stageId: string;
  // Даты опциональны: РП создаёт без дат, МП/Админ может указать сразу.
  plannedStartDate?: string | null;
  plannedEndDate?: string | null;
  parentTaskId?: string | null;
  // Необязательное окно-пожелание РП.
  desiredStartDate?: string | null;
  desiredEndDate?: string | null;
  // Обязателен при доработке (parentTaskId задан): «что исправлено» по замечаниям.
  comment?: string | null;
}

export interface ApproveTaskRequest {
  plannedStartDate: string;
  plannedEndDate: string;
}

export interface UpdateTaskDatesRequest {
  newStartDate: string;
  newEndDate: string;
}

// Обе даты null = очистить окно-пожелание.
export interface UpdateDesiredWindowRequest {
  desiredStartDate: string | null;
  desiredEndDate: string | null;
}

export interface RejectTaskRequest {
  comment: string;
  // Файлы, приложенные при отклонении (опционально); привязываются к кругу в истории.
  attachmentIds?: string[];
}

export interface ResubmitTaskRequest {
  comment: string;
  attachmentIds?: string[];
}

// Стадия ПСИ: РП-владелец / МП / Админ предлагает примерные даты ПСИ.
export interface ProposePsiDatesRequest {
  psiStartDate: string;
  psiEndDate: string;
}

// --- Подзадачи ---

export interface SubTaskDto {
  id: string;
  taskId: string;
  role: string;
  assigneeId: string;
  assigneeName: string;
  title: string;
  status: string;
  comment: string | null;
  decidedByName: string | null;
  decidedAt: string | null;
  createdAt: string;
  parentSubTaskId: string | null;
  previousComment: string | null;
  // Критичность замечания (исполнитель) и причина снятия замечания (вето МП).
  severity: string | null;
  dismissalReason: string | null;
  // Устранение мелкого замечания (приёмка-с-замечаниями): Open/AnsweredByRp/Resolved/Accepted + ответ РП.
  remediationState: string | null;
  remediationResponse: string | null;
  // Решение МП/Админа по устранению (приёмка/отклонение): кто и когда.
  remediationDecidedByName: string | null;
  remediationDecidedAt: string | null;
  // Период планового выполнения (ставит МП): начало и конец/крайний срок; null — не задан.
  startDate: string | null;
  deadline: string | null;
  // Файлы задачи, привязанные к подзадаче (раздача файлов).
  attachments: AttachmentDto[];
  // Предыдущие итерации подзадачи в цепочке доработок (для исполнителя): прошлые проверки.
  history: SubTaskHistoryEntryDto[];
}

// Предок подзадачи по цепочке доработок (ParentSubTaskId): что было в прошлом круге.
export interface SubTaskHistoryEntryDto {
  subTaskId: string;
  reworkLabel: string | null;
  status: string;
  comment: string | null;
  severity: string | null;
  dismissalReason: string | null;
  decidedByName: string | null;
  decidedAt: string | null;
  createdAt: string;
  attachments: AttachmentDto[];
}

export interface MySubTaskDto {
  id: string;
  taskId: string;
  role: string;
  title: string;
  status: string;
  comment: string | null;
  decidedByName: string | null;
  decidedAt: string | null;
  createdAt: string;
  contractNumber: string;
  systemName: string;
  stageName: string;
  taskStatus: string;
  taskPlannedStartDate: string | null;
  taskPlannedEndDate: string | null;
}

// Режим «Назначение подзадач»: желаемое состояние одной Pending-подзадачи (файлы + срок +
// исполнитель). id == null — новая подзадача; attachmentIds — полный набор файлов для неё.
export interface SubTaskAssignmentDraft {
  id: string | null;
  role: string;
  assigneeId: string;
  title: string;
  startDate: string | null;
  deadline: string | null;
  attachmentIds: string[];
}

export interface SaveSubTaskAssignmentsRequest {
  subTasks: SubTaskAssignmentDraft[];
}

export interface MakeDecisionRequest {
  isApproved: boolean;
  comment?: string | null;
  // Обязательна при замечании: 'Critical' → круг доработки, 'Minor' → приёмка-с-замечаниями.
  severity?: string | null;
}

// Проверка легитимности замечаний МП: по каждому — подтвердить или снять (с обоснованием).
export interface CommentVerdict {
  subTaskId: string;
  isLegitimate: boolean;
  dismissalReason?: string | null;
}

export interface ReviewCommentsRequest {
  verdicts: CommentVerdict[];
}

// Приёмка-с-замечаниями: ответ РП (текст) на мелкое замечание.
export interface AnswerMinorCommentRequest {
  response: string;
}

// Приёмка-с-замечаниями: финальное решение МП/Админа по устранению (принять/отклонить + файлы).
export interface DecideMinorRemediationRequest {
  isAccepted: boolean;
  rejectionReason?: string | null;
  attachmentIds?: string[];
}

// Решение МП-валидатора по ПСИ: нет замечаний / критичное (допоказ) / мелкое + ссылка на запись.
export interface MakePsiDecisionRequest {
  isApproved: boolean;
  comment?: string | null;
  severity?: string | null;
  recordLink?: string | null;
}

export interface AddSubTaskRequest {
  role: SubTaskRole;
  assigneeId: string;
  title: string;
  // Необязательный период подзадачи (YYYY-MM-DD): начало и конец/крайний срок.
  startDate?: string | null;
  deadline?: string | null;
}

export interface ReassignSubTaskRequest {
  assigneeId: string;
}

// --- Шаблоны подзадач ---

export interface SubTaskTemplateDto {
  id: string;
  role: string;
  title: string;
  isDefault: boolean;
  createdByName: string;
  createdAt: string;
}

export interface CreateSubTaskTemplateRequest {
  role: SubTaskRole;
  title: string;
}

export interface UpdateSubTaskTemplateRequest {
  title: string;
}

// --- Типы документов (справочник) ---

export interface DocumentTypeDto {
  id: string;
  name: string;
  orderNumber: number;
  isActive: boolean;
  usedInModernization: boolean;
  usedInMaintenance: boolean;
  usedInMaintenanceAdaptive: boolean;
  requiredForAnalyst: boolean;
  requiredForSre: boolean;
  requiredForReleaseManager: boolean;
}

export interface CreateDocumentTypeRequest {
  name: string;
  orderNumber: number;
  isActive: boolean;
  usedInModernization: boolean;
  usedInMaintenance: boolean;
  usedInMaintenanceAdaptive: boolean;
  requiredForAnalyst: boolean;
  requiredForSre: boolean;
  requiredForReleaseManager: boolean;
}

export type UpdateDocumentTypeRequest = CreateDocumentTypeRequest;

// --- Вложения ---

export interface AttachmentDto {
  id: string;
  ownerType: AttachmentOwnerType;
  ownerId: string;
  kind: FileKind | null;
  version: number | null;
  originalName: string;
  sizeBytes: number;
  uploadedByName: string;
  uploadedAt: string;
  // Тип документа задачи из справочника комплектности (null — этап/подзадача или свободный файл).
  documentTypeId: string | null;
  documentTypeName: string | null;
  // Заполняются только для файлов задачи (вкладка «Файлы»): роль загрузившего (группа
  // «Документы РП»/«Файлы менеджера»), номер круга согласования и версия документа в группе.
  uploaderRole?: string | null;
  iterationNumber?: number | null;
  roundVersion?: number | null;
  isLatestVersion?: boolean;
  // Позиция задачи-источника в цепочке доработок (лента файлов задачи и дерево файлов ГК):
  // 0 — исходная приёмка, 1+ — круг доработки; reworkLabel — человекочитаемая метка.
  reworkNumber?: number | null;
  reworkLabel?: string | null;
}

// Тред согласования РП↔МП (вкладка «Валидация»): круги подача→решение, производные из аудита.
export interface ValidationRoundEventDto {
  kind: 'Submission' | 'Rejection' | 'Approval';
  actorName: string;
  actorRole: string;
  createdAt: string;
  comment: string | null;
  attachments: AttachmentDto[];
}

export interface ValidationRoundDto {
  roundNumber: number;
  submission: ValidationRoundEventDto;
  decision: ValidationRoundEventDto | null;
}

export interface ValidationThreadDto {
  rounds: ValidationRoundDto[];
  isArchived: boolean;
}

// Дерево файлов ГК (вкладка «Файлы»): этап → цепочки доработок → задачи/подзадачи.
export interface ContractFilesTreeDto {
  contractId: string;
  stages: StageFilesNodeDto[];
}

export interface StageFilesNodeDto {
  stageId: string;
  orderNumber: number;
  name: string;
  stageDocuments: AttachmentDto[];
  chains: TaskChainNodeDto[];
}

export interface TaskChainNodeDto {
  rootTaskId: string;
  tasks: TaskFilesNodeDto[];
}

export interface TaskFilesNodeDto {
  taskId: string;
  reworkNumber: number;
  reworkLabel: string;
  status: string;
  taskFiles: AttachmentDto[];
  subTaskFiles: SubTaskFilesNodeDto[];
}

export interface SubTaskFilesNodeDto {
  subTaskId: string;
  role: string;
  assigneeName: string;
  files: AttachmentDto[];
}

// PATCH /api/attachments/{id}/document-type — null снимает тип.
export interface SetAttachmentDocumentTypeRequest {
  documentTypeId: string | null;
}

// --- Календарь ---

export interface CalendarTaskDto {
  id: string;
  stageId: string;
  contractNumber: string;
  systemName: string;
  stageName: string;
  plannedStartDate: string;
  plannedEndDate: string;
  status: string;
  createdByName: string;
  isFinalDate: boolean;
  isOwner: boolean;
}

// Дорожная карта: один бар = одна приёмка (включая круги доработки и ПСИ-допоказы).
export interface RoadmapTaskDto {
  id: string;
  contractId: string;
  status: TaskStatus;
  startDate: string;
  endDate: string;
  isFinalDate: boolean;
  stageNumber: number;
  isPsiRound: boolean;
  isRework: boolean;
}

export interface RoadmapContractDto {
  id: string;
  contractNumber: string;
  systemName: string;
  kind: ContractKind;
  ownerName: string;
  earliestDate: string | null;
  latestDate: string | null;
  tasks: RoadmapTaskDto[];
}

export interface RoadmapDto {
  contracts: RoadmapContractDto[];
}

export interface DateSlotDto {
  date: string;
  status: DateSlotStatus;
}

// Окно-пожелание РП на календаре (задача ещё без назначенных дат).
export interface DesiredWindowDto {
  id: string;
  stageId: string;
  contractNumber: string;
  systemName: string;
  stageName: string;
  desiredStartDate: string;
  desiredEndDate: string;
  status: string;
  createdByName: string;
  isOwner: boolean;
}

// Окно ПСИ на календаре (стадия ПСИ, даты-пожелание). Не блокирует слоты, видно всем.
export interface PsiWindowDto {
  id: string;
  stageId: string;
  contractNumber: string;
  systemName: string;
  stageName: string;
  psiStartDate: string;
  psiEndDate: string;
  status: string;
  createdByName: string;
  isOwner: boolean;
}

// --- Уведомления ---

export interface NotificationDto {
  id: string;
  kind: string;
  payload: string;
  readAt: string | null;
  createdAt: string;
}

// Единый поток событий (вкладка «История»): вердикты, системные и жизненные исходы + действия.
// Сменяет сырой аудит — outcome типизирован (EventOutcome), kind группирует семантику.
export interface EventDto {
  id: string;
  targetType: string;
  outcome: string;
  kind: string;
  actorName: string | null;
  actorRole: string | null;
  comment: string | null;
  severity: string | null;
  createdAt: string;
  sequence: number;
  entityName: string | null;
  attachments?: AttachmentDto[];
}

// --- Отчёты ---

export interface WeeklyTaskCount {
  weekStart: string;
  count: number;
}

export interface ReportDto {
  contractsByStatus: Record<string, number>;
  contractsByKind: Record<string, number>;
  avgReworkRounds: number;
  avgTaskDurationDays: number;
  commentsByRole: Record<string, number>;
  commentsByAssignee: Record<string, number>;
  overduePlannedDateCount: number;
  tasksPerWeek: WeeklyTaskCount[];
  // V3.7 — производные метрики процесса v3
  psiTaskCount: number;
  psiReshowCount: number;
  psiTaskSharePercent: number;
  dismissedCommentsByRole: Record<string, number>;
  minorCommentCount: number;
  resolvedMinorCommentCount: number;
  avgMinorResolutionDays: number;
  subTasksWithDeadline: number;
  subTasksMetDeadline: number;
  subTasksOverdue: number;
  deadlineCompliancePercent: number;
}

// --- Дашборд ---

export interface DashboardSubTaskDto {
  id: string;
  taskId: string;
  role: string;
  title: string;
  status: string;
  contractNumber: string;
  systemName: string;
  stageName: string;
  createdAt: string;
}

export interface DashboardStatsDto {
  openContracts: number;
  closedContracts: number;
  tasksInProgress: number;
  completedTasks: number;
  avgReworkRounds: number;
}

export interface DashboardDto {
  myContracts: ContractDto[] | null;
  upcomingTasks: TaskDto[] | null;
  openComments: TaskDto[] | null;
  validationQueue: TaskDto[] | null;
  validationQueueCount: number | null;
  approvedAwaitingDistribution: TaskDto[] | null;
  approvedAwaitingDistributionCount: number | null;
  myPendingSubTasks: DashboardSubTaskDto[] | null;
  stats: DashboardStatsDto | null;
  // V3.7 — секции процесса v3
  commentsReviewQueue: TaskDto[] | null;
  commentsReviewQueueCount: number | null;
  psiQueue: TaskDto[] | null;
  psiQueueCount: number | null;
  openMinorComments: TaskDto[] | null;
  openMinorCommentsCount: number | null;
  rejectedTasks: TaskDto[] | null;
  rejectedTasksCount: number | null;
}

// Результат глобального поиска шапки — переиспользует ContractDto/TaskDto.
export interface GlobalSearchResultDto {
  contracts: ContractDto[];
  tasks: TaskDto[];
}
