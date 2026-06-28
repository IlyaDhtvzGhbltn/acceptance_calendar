import { useState, useCallback } from 'react';
import { Modal, Form, Select, AutoComplete, DatePicker, App } from 'antd';
import type { Dayjs } from 'dayjs';
import { useUsers } from '../../hooks/useUsers';
import { useSubTaskTemplates } from '../../hooks/useSubTaskTemplates';
import { useNonWorkingDays } from '../../hooks/useCalendar';
import { isOutsideTaskWindow } from '../../utils/taskWindow';
import { useAddSubTask } from '../../hooks/useSubTasks';
import { subTaskRoleLabels } from '../../constants/labels';
import { getApiErrorMessage } from '../../utils/apiError';
import type { SubTaskRole, UserRole } from '../../api/types';

const { RangePicker } = DatePicker;

interface AddSubTaskModalProps {
  open: boolean;
  taskId: string;
  taskPlannedStartDate?: string | null;
  taskPlannedEndDate?: string | null;
  onClose: () => void;
}

const ROLE_OPTIONS: { value: SubTaskRole; label: string }[] = [
  { value: 'SRE', label: subTaskRoleLabels['SRE'] },
  { value: 'Analyst', label: subTaskRoleLabels['Analyst'] },
  { value: 'ReleaseManager', label: subTaskRoleLabels['ReleaseManager'] },
];

export default function AddSubTaskModal({ open, taskId, taskPlannedStartDate, taskPlannedEndDate, onClose }: AddSubTaskModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm();
  const addSubTask = useAddSubTask();
  const [selectedRole, setSelectedRole] = useState<SubTaskRole | null>(null);
  const { isDisabledDate } = useNonWorkingDays(taskPlannedStartDate ?? undefined);
  const disabledDate = useCallback(
    (current: Dayjs) => isOutsideTaskWindow(current, isDisabledDate, taskPlannedStartDate, taskPlannedEndDate),
    [isDisabledDate, taskPlannedStartDate, taskPlannedEndDate],
  );

  const users = useUsers({
    role: selectedRole as UserRole,
    pageSize: 100,
    enabled: !!selectedRole,
  });

  const templates = useSubTaskTemplates(selectedRole ?? undefined, !!selectedRole);

  // Сброс полей/роли — в handleCancel и handleOk (все пути закрытия модалки), отдельный эффект не нужен.
  const userOptions = (users.data?.data?.items ?? [])
    .filter((u) => u.isActive)
    .map((u) => ({ value: u.id, label: u.fullName }));

  const templateOptions = (templates.data?.data ?? []).map((t) => ({
    value: t.title,
    label: t.title,
  }));

  const handleRoleChange = (role: SubTaskRole) => {
    setSelectedRole(role);
    form.setFieldsValue({ assigneeId: undefined, title: undefined });
  };

  const handleOk = async () => {
    try {
      const values = await form.validateFields();
      await addSubTask.mutateAsync({
        taskId,
        data: {
          role: values.role,
          assigneeId: values.assigneeId,
          title: values.title,
          startDate: values.period?.[0] ? values.period[0].format('YYYY-MM-DD') : null,
          deadline: values.period?.[1] ? values.period[1].format('YYYY-MM-DD') : null,
        },
      });
      message.success('Подзадача добавлена');
      form.resetFields();
      setSelectedRole(null);
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка добавления подзадачи'));
    }
  };

  const handleCancel = () => {
    form.resetFields();
    setSelectedRole(null);
    onClose();
  };

  return (
    <Modal
      title="Добавить подзадачу"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={addSubTask.isPending}
      okText="Добавить"
      cancelText="Отмена"
      width={500}
    >
      <Form form={form} layout="vertical">
        <Form.Item
          name="role"
          label="Роль"
          rules={[{ required: true, message: 'Выберите роль' }]}
        >
          <Select
            placeholder="Выберите роль"
            options={ROLE_OPTIONS}
            onChange={handleRoleChange}
          />
        </Form.Item>
        <Form.Item
          name="assigneeId"
          label="Исполнитель"
          rules={[{ required: true, message: 'Выберите исполнителя' }]}
        >
          <Select
            placeholder="Выберите исполнителя"
            options={userOptions}
            loading={users.isLoading}
            showSearch
            optionFilterProp="label"
            disabled={!selectedRole}
          />
        </Form.Item>
        <Form.Item
          name="title"
          label="Заголовок"
          rules={[{ required: true, message: 'Укажите заголовок' }]}
        >
          <AutoComplete
            placeholder="Введите заголовок или выберите из шаблона"
            options={templateOptions}
            filterOption={(input, option) =>
              (option?.label ?? '').toLowerCase().includes(input.toLowerCase())
            }
            disabled={!selectedRole}
          />
        </Form.Item>
        <Form.Item name="period" label="Период выполнения (необязательно)">
          <RangePicker
            style={{ width: '100%' }}
            format="DD.MM.YYYY"
            placeholder={['Начало', 'Конец']}
            disabledDate={disabledDate}
          />
        </Form.Item>
      </Form>
    </Modal>
  );
}
