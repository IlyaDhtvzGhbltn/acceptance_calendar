import { useState } from 'react';
import { Modal, Form, Select, AutoComplete } from 'antd';
import { useUsers } from '../../../hooks/useUsers';
import { useSubTaskTemplates } from '../../../hooks/useSubTaskTemplates';
import { subTaskRoleLabels } from '../../../constants/labels';
import type { SubTaskRole, UserRole } from '../../../api/types';
import type { DraftItem } from './types';

interface AddDraftModalProps {
  open: boolean;
  onAdd: (draft: Omit<DraftItem, 'clientKey'>) => void;
  onClose: () => void;
}

const ROLE_OPTIONS: { value: SubTaskRole; label: string }[] = [
  { value: 'SRE', label: subTaskRoleLabels['SRE'] },
  { value: 'Analyst', label: subTaskRoleLabels['Analyst'] },
  { value: 'ReleaseManager', label: subTaskRoleLabels['ReleaseManager'] },
];

// Добавление подзадачи в режиме — локально (без API): возвращает черновик в редактор,
// сохранение произойдёт общим батчем по «Сохранить».
export default function AddDraftModal({ open, onAdd, onClose }: AddDraftModalProps) {
  const [form] = Form.useForm();
  const [role, setRole] = useState<SubTaskRole | null>(null);

  const users = useUsers({ role: role as UserRole, pageSize: 100, enabled: !!role });
  const templates = useSubTaskTemplates(role ?? undefined, !!role);

  const userOptions = (users.data?.data?.items ?? [])
    .filter((u) => u.isActive)
    .map((u) => ({ value: u.id, label: u.fullName }));
  const templateOptions = (templates.data?.data ?? []).map((t) => ({ value: t.title, label: t.title }));

  const handleOk = async () => {
    try {
      const v = await form.validateFields();
      onAdd({ id: null, role: v.role, assigneeId: v.assigneeId, title: v.title, startDate: null, deadline: null, attachmentIds: [] });
      form.resetFields();
      setRole(null);
      onClose();
    } catch {
      // ошибки валидации показывает форма
    }
  };

  const handleCancel = () => {
    form.resetFields();
    setRole(null);
    onClose();
  };

  return (
    <Modal
      title="Добавить подзадачу"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      okText="Добавить"
      cancelText="Отмена"
      width={460}
    >
      <Form form={form} layout="vertical">
        <Form.Item name="role" label="Роль" rules={[{ required: true, message: 'Выберите роль' }]}>
          <Select
            placeholder="Выберите роль"
            options={ROLE_OPTIONS}
            onChange={(r: SubTaskRole) => {
              setRole(r);
              form.setFieldsValue({ assigneeId: undefined, title: undefined });
            }}
          />
        </Form.Item>
        <Form.Item name="assigneeId" label="Исполнитель" rules={[{ required: true, message: 'Выберите исполнителя' }]}>
          <Select
            placeholder="Выберите исполнителя"
            options={userOptions}
            loading={users.isLoading}
            showSearch
            optionFilterProp="label"
            disabled={!role}
          />
        </Form.Item>
        <Form.Item name="title" label="Заголовок" rules={[{ required: true, message: 'Укажите заголовок' }]}>
          <AutoComplete
            placeholder="Введите заголовок или выберите из шаблона"
            options={templateOptions}
            filterOption={(input, option) => (option?.label ?? '').toLowerCase().includes(input.toLowerCase())}
            disabled={!role}
          />
        </Form.Item>
      </Form>
    </Modal>
  );
}
