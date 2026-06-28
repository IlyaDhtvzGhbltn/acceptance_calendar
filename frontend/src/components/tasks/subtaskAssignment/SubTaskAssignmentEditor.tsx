import { useCallback, useMemo, useRef, useState } from 'react';
import type { CSSProperties, MouseEvent } from 'react';
import { DndContext, DragOverlay, PointerSensor, useSensor, useSensors } from '@dnd-kit/core';
import type { DragEndEvent, DragStartEvent } from '@dnd-kit/core';
import { Card, Button, Space, Typography, Tag, Alert, Spin, App } from 'antd';
import { PlusOutlined, DownloadOutlined, HolderOutlined } from '@ant-design/icons';
import type { Dayjs } from 'dayjs';
import { useAuthStore } from '../../../stores/authStore';
import { useAttachmentsByOwner } from '../../../hooks/useAttachments';
import { useDocumentTypes } from '../../../hooks/useDocumentTypes';
import { useUsers } from '../../../hooks/useUsers';
import { useNonWorkingDays } from '../../../hooks/useCalendar';
import { useSaveSubTaskAssignments } from '../../../hooks/useSubTasks';
import { subTaskRoleLabels } from '../../../constants/labels';
import { neutral, status } from '../../../theme/tokens';
import { tintedTagStyle } from '../../../theme/statusTag';
import { getLocalizedError } from '../../../constants/errorMessages';
import { isRequiredForRole } from '../../../utils/documentMatching';
import { downloadFile } from '../../../utils/downloadFile';
import { isOutsideTaskWindow } from '../../../utils/taskWindow';
import type { TaskDetailDto, AttachmentDto, DocumentTypeDto, SubTaskDto, UserRole } from '../../../api/types';
import type { DraftItem } from './types';
import FileStrip from './FileStrip';
import SubTaskDropZone from './SubTaskDropZone';
import AddDraftModal from './AddDraftModal';

interface SubTaskAssignmentEditorProps {
  task: TaskDetailDto;
  onExit: () => void;
}

interface SubTaskAssignmentBodyProps extends SubTaskAssignmentEditorProps {
  files: AttachmentDto[];
  docTypes: DocumentTypeDto[];
}

const EDITOR_ROLES = ['SRE', 'Analyst', 'ReleaseManager'] as const;

// Стиль «клавиши» в подсказке по управлению (нейтральные тона antd по умолчанию).
const KBD_STYLE: CSSProperties = {
  padding: '0 5px',
  border: `1px solid ${neutral.border}`,
  borderRadius: 4,
  background: neutral.tableHeader,
  fontFamily: 'monospace',
  fontSize: 12,
};

// Ключ нового черновика. crypto.randomUUID доступен только в secure context (HTTPS/localhost) —
// на прочих деплоях откатываемся на счётчик.
let draftKeyCounter = 0;
function newClientKey(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  draftKeyCounter += 1;
  return `draft-${draftKeyCounter}`;
}

// Снимок черновиков из Pending-подзадач: только исполнительские роли (ПСИ role=MP в раздачу не входит),
// файлы — уже привязанные к подзадаче либо предзаполненные по матрице «тип документа × роль».
function computeInitialDrafts(
  files: AttachmentDto[],
  docTypes: DocumentTypeDto[],
  subTasks: SubTaskDto[],
): DraftItem[] {
  const typeById = new Map(docTypes.map((t) => [t.id, t]));
  return subTasks
    .filter((st) => st.status === 'Pending' && (EDITOR_ROLES as readonly string[]).includes(st.role))
    .map((st) => ({
      clientKey: st.id,
      id: st.id,
      role: st.role,
      assigneeId: st.assigneeId,
      title: st.title,
      startDate: st.startDate,
      deadline: st.deadline,
      attachmentIds:
        st.attachments.length > 0
          ? st.attachments.map((a) => a.id)
          : files
              .filter((f) => f.documentTypeId && isRequiredForRole(typeById.get(f.documentTypeId), st.role))
              .map((f) => f.id),
    }));
}

// Режим редактирования раздачи: лента файлов + drop-зоны подзадач (DnD), правка исполнителя/срока,
// добавление/удаление. Сохранение — единый батч, «Отмена» сбрасывает всё. Файлы и типы приходят
// готовыми из контейнера ниже — черновики инициализируем лениво в useState (React Compiler запрещает
// useEffect/ref-в-рендере).
function SubTaskAssignmentBody({ task, onExit, files, docTypes }: SubTaskAssignmentBodyProps) {
  const { message } = App.useApp();
  const isAdmin = useAuthStore((s) => s.user?.role) === 'Admin';
  const save = useSaveSubTaskAssignments();

  const sre = useUsers({ role: 'SRE' as UserRole, pageSize: 100, enabled: true });
  const analyst = useUsers({ role: 'Analyst' as UserRole, pageSize: 100, enabled: true });
  const rm = useUsers({ role: 'ReleaseManager' as UserRole, pageSize: 100, enabled: true });

  const usersByRole = useMemo(() => {
    const opt = (items: { id: string; fullName: string; isActive: boolean }[] | undefined, loading: boolean) => ({
      options: (items ?? []).filter((u) => u.isActive).map((u) => ({ value: u.id, label: u.fullName })),
      loading,
    });
    return {
      SRE: opt(sre.data?.data?.items, sre.isLoading),
      Analyst: opt(analyst.data?.data?.items, analyst.isLoading),
      ReleaseManager: opt(rm.data?.data?.items, rm.isLoading),
    } as Record<string, { options: { value: string; label: string }[]; loading: boolean }>;
  }, [sre.data, sre.isLoading, analyst.data, analyst.isLoading, rm.data, rm.isLoading]);

  const taskFiles = files;
  const fileById = useMemo(() => new Map(taskFiles.map((f) => [f.id, f])), [taskFiles]);

  // Лента-источник по умолчанию показывает только последние версии файлов; старые — по кнопке.
  const [showAllVersions, setShowAllVersions] = useState(false);
  const hasOlderVersions = useMemo(() => taskFiles.some((f) => f.isLatestVersion === false), [taskFiles]);
  const stripFiles = useMemo(
    () => (showAllVersions ? taskFiles : taskFiles.filter((f) => f.isLatestVersion !== false)),
    [taskFiles, showAllVersions],
  );

  // Множественный выбор файлов в ленте (Ctrl/Shift+клик, как в проводнике): перетаскивание любого
  // выбранного файла переносит в подзадачу всю выборку (handleDragEnd).
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  const selectAnchor = useRef<string | null>(null);

  const handleSelectFile = useCallback(
    (fileId: string, e: MouseEvent) => {
      if (e.shiftKey && selectAnchor.current) {
        const ordered = stripFiles.map((f) => f.id);
        const a = ordered.indexOf(selectAnchor.current);
        const b = ordered.indexOf(fileId);
        if (a !== -1 && b !== -1) {
          const [lo, hi] = a < b ? [a, b] : [b, a];
          setSelectedIds(new Set(ordered.slice(lo, hi + 1)));
          return;
        }
      }
      selectAnchor.current = fileId;
      if (e.ctrlKey || e.metaKey) {
        setSelectedIds((prev) => {
          const next = new Set(prev);
          if (next.has(fileId)) next.delete(fileId);
          else next.add(fileId);
          return next;
        });
        return;
      }
      setSelectedIds(new Set([fileId]));
    },
    [stripFiles],
  );

  const clearSelection = useCallback(() => setSelectedIds(new Set()), []);

  // Период подзадачи ограничен окном задачи ∩ рабочими днями (выходные/праздники/прошлое — из useNonWorkingDays).
  const { isDisabledDate } = useNonWorkingDays(task.plannedStartDate ?? undefined);
  const disabledDate = useCallback(
    (current: Dayjs) => isOutsideTaskWindow(current, isDisabledDate, task.plannedStartDate, task.plannedEndDate),
    [isDisabledDate, task.plannedStartDate, task.plannedEndDate],
  );

  const resolvedSubTasks = useMemo(
    () => (task.subTasks ?? []).filter((st) => st.status !== 'Pending'),
    [task.subTasks],
  );

  const [drafts, setDrafts] = useState<DraftItem[]>(() =>
    computeInitialDrafts(files, docTypes, task.subTasks ?? []),
  );

  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 5 } }));
  const [addOpen, setAddOpen] = useState(false);
  const [activeDragId, setActiveDragId] = useState<string | null>(null);

  const handleDragStart = (e: DragStartEvent) => setActiveDragId(String(e.active.id));

  const handleDragEnd = (e: DragEndEvent) => {
    const { active, over } = e;
    setActiveDragId(null);
    if (!over) return;
    const draggedId = String(active.id);
    const clientKey = String(over.id);
    // Тянем выбранный файл — переносим всю выборку; невыбранный — только его (как в проводнике).
    const ids = selectedIds.has(draggedId) ? [...selectedIds] : [draggedId];
    setDrafts((prev) =>
      prev.map((d) =>
        d.clientKey === clientKey
          ? { ...d, attachmentIds: [...new Set([...d.attachmentIds, ...ids])] }
          : d,
      ),
    );
  };

  const patchDraft = (clientKey: string, patch: Partial<DraftItem>) =>
    setDrafts((prev) => prev.map((d) => (d.clientKey === clientKey ? { ...d, ...patch } : d)));

  const removeFile = (clientKey: string, attachmentId: string) =>
    setDrafts((prev) =>
      prev.map((d) =>
        d.clientKey === clientKey ? { ...d, attachmentIds: d.attachmentIds.filter((a) => a !== attachmentId) } : d,
      ),
    );

  const removeDraft = (clientKey: string) => setDrafts((prev) => prev.filter((d) => d.clientKey !== clientKey));

  const addDraft = (draft: Omit<DraftItem, 'clientKey'>) =>
    setDrafts((prev) => [...prev, { ...draft, clientKey: newClientKey() }]);

  const handleDownload = async (id: string, name: string) => {
    try {
      await downloadFile(id, name);
    } catch {
      message.error('Ошибка скачивания файла');
    }
  };

  const [downloadingSelected, setDownloadingSelected] = useState(false);

  // Скачивание выборки — последовательно: браузер блокирует параллельные загрузки.
  const handleDownloadSelected = async () => {
    setDownloadingSelected(true);
    try {
      for (const id of selectedIds) {
        const file = fileById.get(id);
        if (file) await downloadFile(id, file.originalName);
      }
    } catch {
      message.error('Ошибка скачивания файлов');
    } finally {
      setDownloadingSelected(false);
    }
  };

  const isApproved = task.status === 'Approved';

  const handleSave = async () => {
    for (const d of drafts) {
      if (!d.assigneeId) {
        message.error('У каждой подзадачи должен быть исполнитель');
        return;
      }
      if (d.id === null && !d.title.trim()) {
        message.error('Укажите название новой подзадачи');
        return;
      }
    }
    if (isApproved && drafts.length === 0) {
      message.error('Нужна хотя бы одна подзадача для запуска');
      return;
    }
    try {
      await save.mutateAsync({
        taskId: task.id,
        data: {
          subTasks: drafts.map((d) => ({
            id: d.id,
            role: d.role,
            assigneeId: d.assigneeId,
            title: d.title,
            startDate: d.startDate,
            deadline: d.deadline,
            attachmentIds: d.attachmentIds,
          })),
        },
      });
      message.success(isApproved ? 'Подзадачи назначены, задача переведена в работу' : 'Раздача сохранена');
      onExit();
    } catch (e) {
      message.error(getLocalizedError(e, 'Ошибка сохранения раздачи'));
    }
  };

  const grouped = EDITOR_ROLES.map((role) => ({ role, items: drafts.filter((d) => d.role === role) })).filter(
    (g) => g.items.length > 0,
  );

  return (
    <DndContext sensors={sensors} onDragStart={handleDragStart} onDragEnd={handleDragEnd}>
      <Space direction="vertical" size={16} style={{ width: '100%' }}>
        <Alert
          type="info"
          showIcon
          message="Как раздать файлы по подзадачам"
          description={
            <Space direction="vertical" size={2} style={{ marginTop: 4 }}>
              <Typography.Text>
                <HolderOutlined /> Перетащите файл за значок-ручку слева на чипе в карточку нужной
                подзадачи. Один файл можно дать нескольким подзадачам.
              </Typography.Text>
              <Typography.Text>
                Выбрать несколько: <kbd style={KBD_STYLE}>Ctrl</kbd> (на Mac — <kbd style={KBD_STYLE}>⌘</kbd>)
                + клик — добавить или убрать файл; <kbd style={KBD_STYLE}>Shift</kbd> + клик — выбрать всё
                подряд от первого до текущего.
              </Typography.Text>
              <Typography.Text>
                Затем перетащите <b>любой выбранный</b> файл — переедет сразу вся выборка.
              </Typography.Text>
              <Typography.Text type="secondary">
                {isApproved
                  ? 'После «Сохранить и запустить» задача перейдёт в работу.'
                  : 'Правки сохранятся без смены статуса задачи.'}
              </Typography.Text>
            </Space>
          }
        />

        <Card
          size="small"
          title={`Файлы задачи${selectedIds.size > 1 ? ` · выбрано ${selectedIds.size}` : ''}`}
          extra={
            <Space size={4}>
              {selectedIds.size > 0 && (
                <Button
                  type="link"
                  size="small"
                  icon={<DownloadOutlined />}
                  loading={downloadingSelected}
                  onClick={handleDownloadSelected}
                >
                  Скачать выбранные ({selectedIds.size})
                </Button>
              )}
              {hasOlderVersions && (
                <Button
                  type="link"
                  size="small"
                  onClick={() => {
                    setShowAllVersions((v) => !v);
                    clearSelection();
                  }}
                >
                  {showAllVersions ? 'Только последние версии' : 'Показать все версии'}
                </Button>
              )}
            </Space>
          }
        >
          <FileStrip
            files={stripFiles}
            selectedIds={selectedIds}
            onSelect={handleSelectFile}
            onDownload={handleDownload}
          />
        </Card>

        {grouped.map((g) => (
          <div key={g.role}>
            <Typography.Text strong>{subTaskRoleLabels[g.role] || g.role}</Typography.Text>
            <div
              style={{
                display: 'grid',
                gridTemplateColumns: 'repeat(auto-fill, minmax(280px, 1fr))',
                gap: 12,
                marginTop: 8,
              }}
            >
              {g.items.map((d) => (
                <SubTaskDropZone
                  key={d.clientKey}
                  draft={d}
                  userOptions={usersByRole[d.role]?.options ?? []}
                  usersLoading={usersByRole[d.role]?.loading ?? false}
                  fileById={fileById}
                  disabledDate={disabledDate}
                  onChange={(patch) => patchDraft(d.clientKey, patch)}
                  onRemoveFile={(aid) => removeFile(d.clientKey, aid)}
                  onRemove={() => removeDraft(d.clientKey)}
                />
              ))}
            </div>
          </div>
        ))}

        {isAdmin && (
          <Button icon={<PlusOutlined />} onClick={() => setAddOpen(true)} style={{ alignSelf: 'flex-start' }}>
            Добавить подзадачу
          </Button>
        )}

        {resolvedSubTasks.length > 0 && (
          <Card size="small" title="Решённые подзадачи (только просмотр)">
            <Space direction="vertical" size={8} style={{ width: '100%' }}>
              {resolvedSubTasks.map((st) => (
                <div key={st.id}>
                  <Tag>{subTaskRoleLabels[st.role] || st.role}</Tag>
                  <Typography.Text>{st.title}</Typography.Text>
                  <span style={{ marginLeft: 8 }}>
                    {st.attachments.map((a) => (
                      <Button
                        key={a.id}
                        type="link"
                        size="small"
                        icon={<DownloadOutlined />}
                        onClick={() => handleDownload(a.id, a.originalName)}
                      >
                        {a.originalName}
                      </Button>
                    ))}
                  </span>
                </div>
              ))}
            </Space>
          </Card>
        )}

        <Space>
          <Button type="primary" loading={save.isPending} onClick={handleSave}>
            {isApproved ? 'Сохранить и запустить' : 'Сохранить'}
          </Button>
          <Button onClick={onExit}>Отмена</Button>
        </Space>
      </Space>

      <DragOverlay>
        {activeDragId ? (
          <Tag style={{ ...tintedTagStyle(status.blue), padding: '2px 8px' }}>
            {selectedIds.has(activeDragId) && selectedIds.size > 1
              ? `Файлов: ${selectedIds.size}`
              : fileById.get(activeDragId)?.originalName}
          </Tag>
        ) : null}
      </DragOverlay>

      <AddDraftModal open={addOpen} onAdd={addDraft} onClose={() => setAddOpen(false)} />
    </DndContext>
  );
}

// Контейнер: грузит файлы и типы документов (до готовности — спиннер), чтобы редактор получил
// данные синхронно и инициализировал черновики ленивым useState.
export default function SubTaskAssignmentEditor({ task, onExit }: SubTaskAssignmentEditorProps) {
  const { data: filesData, isLoading: filesLoading } = useAttachmentsByOwner('Task', task.id);
  const { data: docTypesData, isLoading: typesLoading } = useDocumentTypes(true);

  if (filesLoading || typesLoading || !filesData?.data || !docTypesData?.data) {
    return (
      <div style={{ textAlign: 'center', padding: 32 }}>
        <Spin />
      </div>
    );
  }

  return (
    <SubTaskAssignmentBody task={task} onExit={onExit} files={filesData.data} docTypes={docTypesData.data} />
  );
}
