import { useEffect } from 'react';
import { Modal, Form, Select, Typography, App } from 'antd';
import { useAssignableUsers } from '../../hooks/useUsers';
import { useReassignSubTask } from '../../hooks/useSubTasks';
import { getApiErrorMessage } from '../../utils/apiError';

// Минимум для смены исполнителя — переиспользуется карточкой задачи и «Мои подзадачи».
export interface ReassignTarget {
  id: string;
  role: string;
  assigneeName?: string;
}

interface ReassignSubTaskModalProps {
  open: boolean;
  subTask: ReassignTarget | null;
  onClose: () => void;
}

export default function ReassignSubTaskModal({ open, subTask, onClose }: ReassignSubTaskModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm();
  const reassign = useReassignSubTask();

  const users = useAssignableUsers(subTask?.role, open && !!subTask);

  useEffect(() => {
    if (!open) {
      form.resetFields();
    }
  }, [open, form]);

  const userOptions = (users.data?.data ?? []).map((u) => ({ value: u.id, label: u.fullName }));

  const handleOk = async () => {
    if (!subTask) return;
    try {
      const values = await form.validateFields();
      await reassign.mutateAsync({
        id: subTask.id,
        data: { assigneeId: values.assigneeId },
      });
      message.success('Исполнитель изменён');
      form.resetFields();
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка смены исполнителя'));
    }
  };

  const handleCancel = () => {
    form.resetFields();
    onClose();
  };

  return (
    <Modal
      title="Сменить исполнителя"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={reassign.isPending}
      okText="Сохранить"
      cancelText="Отмена"
      width={450}
    >
      {subTask?.assigneeName && (
        <div style={{ marginBottom: 16 }}>
          <Typography.Text type="secondary">
            Текущий исполнитель: {subTask.assigneeName}
          </Typography.Text>
        </div>
      )}
      <Form form={form} layout="vertical">
        <Form.Item
          name="assigneeId"
          label="Новый исполнитель"
          rules={[{ required: true, message: 'Выберите исполнителя' }]}
        >
          <Select
            placeholder="Выберите исполнителя"
            options={userOptions}
            loading={users.isLoading}
            showSearch
            optionFilterProp="label"
          />
        </Form.Item>
      </Form>
    </Modal>
  );
}
