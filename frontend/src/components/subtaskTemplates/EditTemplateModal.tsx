import { useEffect } from 'react';
import { Modal, Form, Input, Tag, App } from 'antd';
import { useUpdateTemplate } from '../../hooks/useSubTaskTemplates';
import { subTaskRoleLabels, roleTagColors } from '../../constants/labels';
import { tintedTagStyle } from '../../theme/statusTag';
import { getApiErrorMessage } from '../../utils/apiError';
import type { SubTaskTemplateDto } from '../../api/types';

interface EditTemplateModalProps {
  open: boolean;
  template: SubTaskTemplateDto | null;
  onClose: () => void;
}

interface EditTemplateFormValues {
  title: string;
}

export default function EditTemplateModal({ open, template, onClose }: EditTemplateModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<EditTemplateFormValues>();
  const updateTemplate = useUpdateTemplate();

  useEffect(() => {
    if (template && open) {
      form.setFieldsValue({ title: template.title });
    }
  }, [template, open, form]);

  const handleOk = async () => {
    if (!template) return;

    try {
      const values = await form.validateFields();
      await updateTemplate.mutateAsync({ id: template.id, data: values });
      message.success('Шаблон обновлён');
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка обновления шаблона'));
    }
  };

  return (
    <Modal
      title="Редактировать шаблон"
      open={open}
      onOk={handleOk}
      onCancel={() => { form.resetFields(); onClose(); }}
      confirmLoading={updateTemplate.isPending}
      okText="Сохранить"
      cancelText="Отмена"
    >
      <div style={{ marginBottom: 16 }}>
        <span style={{ marginRight: 8 }}>Роль:</span>
        <Tag style={tintedTagStyle(roleTagColors[template?.role ?? ''])}>
          {subTaskRoleLabels[template?.role ?? ''] ?? template?.role}
        </Tag>
      </div>
      <Form<EditTemplateFormValues> form={form} layout="vertical">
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
