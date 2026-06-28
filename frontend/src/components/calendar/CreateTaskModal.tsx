import { useEffect, useState } from 'react';
import { Modal, Form, Select, Alert, DatePicker, Upload, Button, Steps, Input, App } from 'antd';
import {
  InboxOutlined,
  SolutionOutlined,
  PaperClipOutlined,
  ArrowRightOutlined,
  ArrowLeftOutlined,
  CheckOutlined,
} from '@ant-design/icons';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import type { UploadFile } from 'antd';
import { Link } from 'react-router-dom';
import { useContracts } from '../../hooks/useContracts';
import { useStagesByContract } from '../../hooks/useStages';
import { useCreateTask, useTasksByStage } from '../../hooks/useTasks';
import { useUploadAttachment } from '../../hooks/useAttachments';
import { useNonWorkingDays } from '../../hooks/useCalendar';
import { useDocumentTypes } from '../../hooks/useDocumentTypes';
import { useAuthStore } from '../../stores/authStore';
import { getLocalizedError } from '../../constants/errorMessages';
import { ALLOWED_EXTENSIONS, validateFile } from '../../utils/fileValidation';
import { isApplicableToKind } from '../../utils/documentTypes';
import { status } from '../../theme/tokens';

const { RangePicker } = DatePicker;

interface CreateTaskModalProps {
  open: boolean;
  parentTaskId?: string;
  stageId?: string;
  contractNumber?: string;
  // Клик по дню в календаре: предзаполняет начало окна-пожелания (YYYY-MM-DD), конец РП задаёт сам.
  initialStartDate?: string;
  onClose: () => void;
}

interface CreateTaskFormValues {
  contractId: string;
  stageId: string;
  desiredWindow?: [Dayjs, Dayjs] | null;
  comment?: string;
}

export default function CreateTaskModal({
  open,
  parentTaskId,
  stageId: preselectedStageId,
  contractNumber: preselectedContractNumber,
  initialStartDate,
  onClose,
}: CreateTaskModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<CreateTaskFormValues>();
  const createTask = useCreateTask();
  const uploadAttachment = useUploadAttachment();
  const { isDisabledDate, nonWorkingDays } = useNonWorkingDays();

  const [selectedContractId, setSelectedContractId] = useState<string>('');
  // Шаг 1 — параметры задачи; шаг 2 — прикрепление файлов (буферизуются до создания задачи).
  const [step, setStep] = useState<1 | 2>(1);
  const [bufferedFiles, setBufferedFiles] = useState<UploadFile[]>([]);
  // Тип документа на каждый буферизованный файл (ключ — UploadFile.uid); опционально.
  const [fileTypes, setFileTypes] = useState<Record<string, string | undefined>>({});

  const { data: contractsResponse, isLoading: contractsLoading } = useContracts({
    pageSize: 100,
    status: 'Open',
  });
  const contracts = contractsResponse?.data?.items ?? [];

  // Тип ГК выбранного контракта фильтрует применимые типы документов (как на карточке задачи).
  const { data: docTypesData, isLoading: docTypesLoading } = useDocumentTypes(open);
  const contractKind = contracts.find((c) => c.id === selectedContractId)?.kind;
  const typeOptions = (docTypesData?.data ?? [])
    .filter((dt) => dt.isActive && isApplicableToKind(dt, contractKind))
    .map((dt) => ({ value: dt.id, label: dt.name }));

  const { data: stagesResponse, isLoading: stagesLoading } = useStagesByContract(selectedContractId);
  const stages = stagesResponse?.data ?? [];

  // Доработка: предзаполняем контракт по его номеру, пришедшему из карточки задачи.
  useEffect(() => {
    if (!open || !preselectedContractNumber || contracts.length === 0) return;
    if (selectedContractId) return;

    const match = contracts.find((c) => c.number === preselectedContractNumber);
    if (match) {
      setSelectedContractId(match.id);
      form.setFieldsValue({ contractId: match.id });
    }
  }, [open, preselectedContractNumber, contracts, selectedContractId, form]);

  const user = useAuthStore((s) => s.user);
  // Только МП/Админ выбирает этап вручную; РП — фиксированный первый незавершённый. В доработке этап задан.
  const isPrivileged = user?.role === 'MP' || user?.role === 'Admin';
  const stageSelectable = isPrivileged && !parentTaskId;

  // Автовыбор этапа: при доработке — заданный, иначе первый незавершённый.
  const nextStage = stages.find((s) => !s.isCompleted);

  // Только для новой задачи: блокируем, если на *выбранном* этапе уже есть задача с замечаниями
  // (её нужно продолжать через «Начать доработку»). Проверяем выбранный этап, а не первый —
  // иначе МП заблокируют на 2-м этапе.
  const selectedStageId = Form.useWatch('stageId', form);
  const stageToCheck = parentTaskId ? '' : (selectedStageId ?? '');
  const { data: stageTasksResponse } = useTasksByStage(stageToCheck);
  const reworkableTask = (stageTasksResponse?.data ?? []).find((t) => t.status === 'HasComments');

  useEffect(() => {
    if (!open || stages.length === 0) return;

    if (preselectedStageId) {
      const match = stages.find((s) => s.id === preselectedStageId);
      if (match) form.setFieldsValue({ stageId: preselectedStageId });
    } else if (nextStage) {
      form.setFieldsValue({ stageId: nextStage.id });
    }
  }, [open, preselectedStageId, stages, nextStage, form]);

  // Клик по дню в календаре: подставляем начало окна-пожелания, конец РП дозаполняет сам.
  useEffect(() => {
    if (!open || !initialStartDate) return;
    form.setFieldsValue({
      desiredWindow: [dayjs(initialStartDate), null] as unknown as [Dayjs, Dayjs],
    });
  }, [open, initialStartDate, form]);

  // Подсветка: начало окна задано, а конец нет — пожелание не уйдёт на сервер (см. bothSet в handleCreate).
  const desiredWindowValue = Form.useWatch('desiredWindow', form);
  const onlyStartSet = !!desiredWindowValue?.[0] && !desiredWindowValue?.[1];

  // Шаг 1 → 2: валидируем поля задачи без отправки запроса (задача создаётся только на «Создать»).
  const goToDocuments = async () => {
    if (reworkableTask) return;
    try {
      await form.validateFields();
      setStep(2);
    } catch {
      // validateFields подсветит незаполненные поля
    }
  };

  // Клик по индикатору шага: вперёд — через валидацию, назад — свободно.
  const handleStepChange = (target: number) => {
    if (target === 1) goToDocuments();
    else setStep(1);
  };

  // Финал: создаём задачу, затем грузим буферизованные файлы на её id (Вариант B — атомарно в конце).
  const handleCreate = async () => {
    try {
      const values = await form.validateFields();

      // Даты не указываются: их назначит МП при согласовании.
      // Окно-пожелание — необязательная подсказка РП о желаемых числах (только при заданных обеих границах).
      const [desiredStart, desiredEnd] = values.desiredWindow ?? [];
      const bothSet = !!desiredStart && !!desiredEnd;
      const response = await createTask.mutateAsync({
        stageId: values.stageId,
        parentTaskId: parentTaskId ?? null,
        desiredStartDate: bothSet ? desiredStart.format('YYYY-MM-DD') : null,
        desiredEndDate: bothSet ? desiredEnd.format('YYYY-MM-DD') : null,
        // Комментарий «что исправлено» — только для доработки (см. поле ниже).
        comment: parentTaskId ? values.comment : undefined,
      });

      const taskId = response.data?.id;
      const createdMessage = parentTaskId
        ? 'Доработка отправлена на согласование менеджеру'
        : 'Задача создана, ожидает согласования';

      // Файлы необязательны — без них просто закрываем. Держим UploadFile целиком ради uid → тип.
      const files = bufferedFiles.filter(
        (f): f is UploadFile & { originFileObj: NonNullable<UploadFile['originFileObj']> } =>
          !!f.originFileObj,
      );
      if (!taskId || files.length === 0) {
        message.success(createdMessage);
        handleClose();
        return;
      }

      const results = await Promise.allSettled(
        files.map((f) =>
          uploadAttachment.mutateAsync({
            ownerType: 'Task',
            ownerId: taskId,
            file: f.originFileObj,
            documentTypeId: fileTypes[f.uid],
          }),
        ),
      );
      const failed = results.filter(
        (r) => r.status === 'rejected' || (r.status === 'fulfilled' && !r.value.success),
      ).length;

      // Задача уже создана — закрываем при любом исходе загрузки, иначе повторный «Создать» задублирует задачу.
      if (failed === 0) {
        message.success('Задача создана, файлы загружены');
      } else {
        message.warning(
          `Задача создана, но ${failed} из ${files.length} файлов не загрузились — догрузите их на карточке задачи.`,
        );
      }
      handleClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) {
        setStep(1);
        return;
      }
      // Загрузка файлов обёрнута в allSettled и наружу не бросает — сюда попадают только ошибки создания задачи.
      message.error(getLocalizedError(error, 'Ошибка создания задачи'));
      setStep(1);
    }
  };

  const handleClose = () => {
    form.resetFields();
    setSelectedContractId('');
    setStep(1);
    setBufferedFiles([]);
    setFileTypes({});
    onClose();
  };

  const handleContractChange = (contractId: string) => {
    setSelectedContractId(contractId);
    form.setFieldsValue({ stageId: undefined as unknown as string });
    // Смена контракта может изменить тип ГК — ранее выбранные типы перестают быть применимыми.
    setFileTypes({});
  };

  const isRework = !!parentTaskId;
  const fileCount = bufferedFiles.length;

  const footer =
    step === 1
      ? [
          <Button key="cancel" onClick={handleClose}>
            Отмена
          </Button>,
          <Button
            key="next"
            type="primary"
            icon={<ArrowRightOutlined />}
            iconPosition="end"
            onClick={goToDocuments}
            disabled={!!reworkableTask}
          >
            Далее: документы
          </Button>,
        ]
      : [
          <Button key="back" icon={<ArrowLeftOutlined />} onClick={() => setStep(1)}>
            Назад
          </Button>,
          <Button
            key="create"
            type="primary"
            icon={<CheckOutlined />}
            loading={createTask.isPending || uploadAttachment.isPending}
            onClick={handleCreate}
          >
            {isRework ? 'Создать доработку' : 'Создать задачу'}
          </Button>,
        ];

  return (
    <Modal
      title={isRework ? 'Отправить на доработку' : 'Создать задачу'}
      open={open}
      onCancel={handleClose}
      footer={footer}
      width={560}
      destroyOnHidden
    >
      <Steps
        size="small"
        current={step - 1}
        onChange={handleStepChange}
        items={[
          { title: 'Параметры', icon: <SolutionOutlined /> },
          {
            title: 'Документы',
            description: fileCount > 0 ? `приложено: ${fileCount}` : 'необязательно',
            icon: <PaperClipOutlined />,
          },
        ]}
        style={{ marginBottom: 24, marginTop: 8 }}
      />

      {/* Форму держим смонтированной на обоих шагах, чтобы значения не терялись при «Назад». */}
      <div style={{ display: step === 1 ? 'block' : 'none' }}>
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Даты назначит менеджер приёмки при согласовании"
          description="Укажите контракт и этап. При желании задайте окно-пожелание — менеджер его увидит, но назначит даты сам."
        />
        <Form<CreateTaskFormValues> form={form} layout="vertical">
          <Form.Item
            name="contractId"
            label="Контракт"
            rules={[{ required: true, message: 'Выберите контракт' }]}
          >
            <Select
              showSearch
              placeholder="Выберите контракт"
              loading={contractsLoading}
              optionFilterProp="label"
              onChange={handleContractChange}
              options={contracts.map((c) => ({
                value: c.id,
                label: `${c.number} — ${c.systemName}`,
              }))}
            />
          </Form.Item>

          <Form.Item
            name="stageId"
            label="Этап"
            rules={[{ required: true, message: 'Нет доступного этапа' }]}
            extra={
              !selectedContractId
                ? 'Сначала выберите контракт'
                : !nextStage && !stagesLoading
                  ? 'Все этапы завершены'
                  : stageSelectable
                    ? 'Можно выбрать другой незавершённый этап'
                    : 'Определяется автоматически — первый незавершённый этап'
            }
          >
            <Select
              placeholder={stageSelectable ? 'Выберите этап' : 'Этап определяется автоматически'}
              loading={stagesLoading}
              disabled={!stageSelectable}
              options={stages
                .filter((s) => !s.isCompleted)
                .map((s) => ({
                  value: s.id,
                  label: s.name,
                }))}
            />
          </Form.Item>

          <Form.Item
            name="desiredWindow"
            label="Желаемое окно приёмки (пожелание)"
            validateStatus={onlyStartSet ? 'warning' : undefined}
            extra={
              onlyStartSet
                ? 'Укажите конец окна — иначе пожелание не сохранится и задача уйдёт без дат.'
                : 'Необязательно. Рабочие дни. Менеджер увидит пожелание, но назначит даты сам.'
            }
          >
            <RangePicker
              style={{ width: '100%' }}
              format="DD.MM.YYYY"
              disabledDate={isDisabledDate}
              cellRender={(current, info) => {
                // Нерабочие дни перечёркиваем крестиком в дополнение к серому цвету.
                // Источник тот же, что у disabledDate, — никакого расхождения с блокировкой.
                if (info.type !== 'date') return info.originNode;
                if (!nonWorkingDays.has((current as Dayjs).format('YYYY-MM-DD'))) return info.originNode;
                return (
                  <>
                    {info.originNode}
                    <span
                      aria-hidden
                      style={{
                        position: 'absolute',
                        inset: 0,
                        display: 'flex',
                        alignItems: 'center',
                        justifyContent: 'center',
                        pointerEvents: 'none',
                        color: status.red,
                        fontSize: 14,
                        lineHeight: 1,
                      }}
                    >
                      ✕
                    </span>
                  </>
                );
              }}
              allowEmpty={[true, true]}
            />
          </Form.Item>

          {/* Доработка: РП обязан описать, что исправлено — комментарий видят автор замечания, МП, админ. */}
          {isRework && (
            <Form.Item
              name="comment"
              label="Что исправлено по замечаниям"
              rules={[
                { required: true, message: 'Опишите, что исправлено' },
                { max: 2000, message: 'Не более 2000 символов' },
              ]}
            >
              <Input.TextArea
                rows={4}
                maxLength={2000}
                showCount
                placeholder="Опишите, что исправлено по замечаниям исполнителя..."
              />
            </Form.Item>
          )}
        </Form>

        {reworkableTask && (
          <Alert
            type="warning"
            showIcon
            message="В этом этапе есть задача с замечаниями"
            description={
              <>
                Создавать новую задачу нельзя — продолжите через доработку.{' '}
                <Link to={`/tasks/${reworkableTask.id}`} onClick={handleClose}>
                  Открыть задачу
                </Link>
              </>
            }
          />
        )}
      </div>

      <div style={{ display: step === 2 ? 'block' : 'none' }}>
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Документы на приёмку — необязательно"
          description="Приложите документы задачи сейчас или позже на карточке. До согласования менеджером приложенные файлы можно удалять."
        />
        <Upload.Dragger
          multiple
          fileList={bufferedFiles}
          // Валидируем и буферизуем (antd проставит originFileObj в onChange); на сервер грузим после создания задачи.
          beforeUpload={(file) => {
            const validationError = validateFile(file);
            if (validationError) {
              message.error(validationError);
              return Upload.LIST_IGNORE;
            }
            return false;
          }}
          onChange={({ fileList }) => {
            setBufferedFiles(fileList);
            // Чистим типы удалённых файлов, чтобы не отправить тип для отсутствующего uid.
            const uids = new Set(fileList.map((f) => f.uid));
            setFileTypes((prev) =>
              Object.fromEntries(Object.entries(prev).filter(([uid]) => uids.has(uid))),
            );
          }}
          itemRender={(originNode, file) => (
            <div>
              {originNode}
              {/* Клик по селекту не должен открывать диалог выбора файла у Dragger. */}
              <div onClick={(e) => e.stopPropagation()}>
                <Select
                  size="small"
                  allowClear
                  showSearch
                  optionFilterProp="label"
                  loading={docTypesLoading}
                  notFoundContent={
                    docTypesLoading ? undefined : 'Нет применимых типов для вида работ ГК'
                  }
                  placeholder="Тип документа (необязательно)"
                  style={{ width: '100%', marginTop: 4 }}
                  value={fileTypes[file.uid]}
                  options={typeOptions}
                  onChange={(value) => setFileTypes((prev) => ({ ...prev, [file.uid]: value }))}
                />
              </div>
            </div>
          )}
        >
          <p className="ant-upload-drag-icon">
            <InboxOutlined />
          </p>
          <p className="ant-upload-text">Нажмите или перетащите файлы</p>
          <p className="ant-upload-hint">
            Допустимые форматы: {ALLOWED_EXTENSIONS.join(', ')}. Макс. размер: 50 МБ
          </p>
        </Upload.Dragger>
      </div>
    </Modal>
  );
}
