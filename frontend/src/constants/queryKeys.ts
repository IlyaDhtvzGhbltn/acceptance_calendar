export const queryKeys = {
  users: {
    all: ['users'] as const,
    detail: (id: string) => ['users', id] as const,
  },
  contracts: {
    all: ['contracts'] as const,
    detail: (id: string) => ['contracts', id] as const,
    files: (id: string) => ['contracts', id, 'files'] as const,
  },
  stages: {
    byContract: (contractId: string) => ['stages', 'byContract', contractId] as const,
    detail: (id: string) => ['stages', id] as const,
  },
  tasks: {
    all: ['tasks'] as const,
    byStage: (stageId: string) => ['tasks', 'byStage', stageId] as const,
    detail: (id: string) => ['tasks', id] as const,
    validationThread: (id: string) => ['tasks', id, 'validationThread'] as const,
    chainFiles: (id: string) => ['tasks', id, 'chainFiles'] as const,
  },
  subtasks: {
    all: ['subtasks'] as const,
    byTask: (taskId: string) => ['subtasks', 'byTask', taskId] as const,
    my: ['subtasks', 'my'] as const,
  },
  subtaskTemplates: {
    all: ['subtaskTemplates'] as const,
  },
  documentTypes: {
    all: ['documentTypes'] as const,
  },
  attachments: {
    byOwner: (ownerType: string, ownerId: string) =>
      ['attachments', ownerType, ownerId] as const,
  },
  calendar: {
    slots: ['calendar', 'slots'] as const,
    view: ['calendar', 'view'] as const,
    wishes: ['calendar', 'wishes'] as const,
    psiWindows: ['calendar', 'psiWindows'] as const,
    contractInfo: ['calendar', 'contractInfo'] as const,
  },
  notifications: {
    all: ['notifications'] as const,
    unreadCount: ['notifications', 'unreadCount'] as const,
  },
  events: {
    all: ['events'] as const,
  },
  reports: {
    all: ['reports'] as const,
  },
  dashboard: {
    all: ['dashboard'] as const,
  },
  roadmap: {
    all: ['roadmap'] as const,
  },
  search: {
    query: (q: string) => ['search', q] as const,
  },
} as const;
