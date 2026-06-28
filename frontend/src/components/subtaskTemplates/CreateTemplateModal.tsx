import { Modal, Form, Input, Select, App } from 'antd';
import { useCreateTemplate } from '../../hooks/useSubTaskTemplates';
import { subTaskRoleLabels } from '../../constants/labels';
import { getApiErrorMessage } from '../../utils/apiError';
import type { SubTaskRole } from '../../api/types';

interface CreateTemplateModalProps {
  open: boolean;
  onClose: () => void;
}

interface CreateTemplateFormValues {
  role: SubTaskRole;
  title: string;
}

const roleOptions = Object.entries(subTaskRoleLabels).map(([value, label]) => ({ value, label }));

export default function CreateTemplateModal({ open, onClose }: CreateTemplateModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<CreateTemplateFormValues>();
  const createTemplate = useCreateTemplate();

  const handleOk = async () => {
    try {
      const values = await form.validateFields();
      await createTemplate.mutateAsync(values);
      message.success('Шаблон создан');
      onClose();
      form.resetFields();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка создания шаблона'));
    }
  };

  const handleCancel = () => {
    onClose();
    form.resetFields();
  };

  return (
    <Modal
      title="Создать шаблон подзадачи"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={createTemplate.isPending}
      okText="Создать"
      cancelText="Отмена"
    >
      <Form<CreateTemplateFormValues> form={form} layout="vertical">
        <Form.Item
          name="role"
          label="Роль"
          rules={[{ required: true, message: 'Выберите роль' }]}
        >
          <Select options={roleOptions} placeholder="Выберите роль" />
        </Form.Item>
        <Form.Item
          name="title"
          label="Заголовок"
          rules={[{ required: true, message: 'Введите заголовок' }]}
        >
          <Input maxLength={500} />
        </Form.Item>
      </Form>
    </Modal>
  );
}
