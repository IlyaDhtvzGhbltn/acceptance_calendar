import { Modal, Form, Input, DatePicker, App } from 'antd';
import { useCreateStage } from '../../hooks/useStages';
import { getApiErrorMessage } from '../../utils/apiError';
import type { Dayjs } from 'dayjs';

interface CreateStageModalProps {
  open: boolean;
  contractId: string;
  onClose: () => void;
}

interface CreateStageFormValues {
  name: string;
  plannedDate: Dayjs | null;
}

export default function CreateStageModal({ open, contractId, onClose }: CreateStageModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<CreateStageFormValues>();
  const createStage = useCreateStage();

  const handleOk = async () => {
    try {
      const values = await form.validateFields();

      const response = await createStage.mutateAsync({
        contractId,
        name: values.name,
        plannedDate: values.plannedDate ? values.plannedDate.format('YYYY-MM-DD') : null,
      });

      if (response.success) {
        message.success('Этап создан');
        onClose();
        form.resetFields();
      } else {
        message.error(response.error?.message || 'Ошибка создания этапа');
      }
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка создания этапа'));
    }
  };

  const handleCancel = () => {
    onClose();
    form.resetFields();
  };

  return (
    <Modal
      title="Добавить этап"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={createStage.isPending}
      okText="Создать"
      cancelText="Отмена"
    >
      <Form<CreateStageFormValues> form={form} layout="vertical">
        <Form.Item
          name="name"
          label="Название этапа"
          rules={[{ required: true, message: 'Введите название этапа' }]}
        >
          <Input />
        </Form.Item>
        <Form.Item name="plannedDate" label="Плановая дата">
          <DatePicker style={{ width: '100%' }} />
        </Form.Item>
      </Form>
    </Modal>
  );
}
