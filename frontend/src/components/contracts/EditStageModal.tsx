import { useEffect } from 'react';
import { Modal, Form, Input, DatePicker, App } from 'antd';
import dayjs from 'dayjs';
import { useUpdateStage } from '../../hooks/useStages';
import { getApiErrorMessage } from '../../utils/apiError';
import type { StageDto } from '../../api/types';
import type { Dayjs } from 'dayjs';

interface EditStageModalProps {
  open: boolean;
  stage: StageDto | null;
  onClose: () => void;
}

interface EditStageFormValues {
  name: string;
  plannedDate: Dayjs | null;
}

export default function EditStageModal({ open, stage, onClose }: EditStageModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<EditStageFormValues>();
  const updateStage = useUpdateStage();

  useEffect(() => {
    if (stage && open) {
      form.setFieldsValue({
        name: stage.name,
        plannedDate: stage.plannedDate ? dayjs(stage.plannedDate) : null,
      });
    }
  }, [stage, open, form]);

  const handleOk = async () => {
    if (!stage) return;

    try {
      const values = await form.validateFields();

      const response = await updateStage.mutateAsync({
        id: stage.id,
        data: {
          name: values.name,
          plannedDate: values.plannedDate ? values.plannedDate.format('YYYY-MM-DD') : null,
        },
      });

      if (response.success) {
        message.success('Этап обновлён');
        onClose();
      } else {
        message.error(response.error?.message || 'Ошибка обновления этапа');
      }
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка обновления этапа'));
    }
  };

  return (
    <Modal
      title="Редактировать этап"
      open={open}
      onOk={handleOk}
      onCancel={() => { form.resetFields(); onClose(); }}
      confirmLoading={updateStage.isPending}
      okText="Сохранить"
      cancelText="Отмена"
    >
      <Form<EditStageFormValues> form={form} layout="vertical">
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
