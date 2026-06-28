import { useEffect } from 'react';
import { Modal, Form, DatePicker, App } from 'antd';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import { useUpdateTaskDates } from '../../hooks/useTasks';
import { useNonWorkingDays } from '../../hooks/useCalendar';
import { getLocalizedError } from '../../constants/errorMessages';

interface EditTaskDatesModalProps {
  open: boolean;
  taskId: string;
  currentStart: string;
  currentEnd: string;
  onClose: () => void;
}

interface DatesFormValues {
  newStartDate: Dayjs;
  newEndDate: Dayjs;
}

export default function EditTaskDatesModal({
  open,
  taskId,
  currentStart,
  currentEnd,
  onClose,
}: EditTaskDatesModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<DatesFormValues>();
  const updateDates = useUpdateTaskDates();
  const { isDisabledDate } = useNonWorkingDays(currentStart);

  useEffect(() => {
    if (open) {
      form.setFieldsValue({
        newStartDate: dayjs(currentStart),
        newEndDate: dayjs(currentEnd),
      });
    }
  }, [open, currentStart, currentEnd, form]);

  const handleOk = async () => {
    try {
      const values = await form.validateFields();
      await updateDates.mutateAsync({
        id: taskId,
        data: {
          newStartDate: values.newStartDate.format('YYYY-MM-DD'),
          newEndDate: values.newEndDate.format('YYYY-MM-DD'),
        },
      });
      message.success('Даты задачи обновлены');
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getLocalizedError(error, 'Ошибка обновления дат'));
    }
  };

  const handleCancel = () => {
    form.resetFields();
    onClose();
  };

  return (
    <Modal
      title="Сдвинуть даты задачи"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={updateDates.isPending}
      okText="Сохранить"
      cancelText="Отмена"
    >
      <Form<DatesFormValues> form={form} layout="vertical">
        <Form.Item
          name="newStartDate"
          label="Новая дата начала"
          rules={[{ required: true, message: 'Укажите дату начала' }]}
        >
          <DatePicker style={{ width: '100%' }} disabledDate={isDisabledDate} />
        </Form.Item>
        <Form.Item
          name="newEndDate"
          label="Новая дата окончания"
          dependencies={['newStartDate']}
          rules={[
            { required: true, message: 'Укажите дату окончания' },
            ({ getFieldValue }) => ({
              validator(_, value) {
                const start = getFieldValue('newStartDate');
                if (!value || !start || value.isSameOrAfter(start, 'day')) {
                  return Promise.resolve();
                }
                return Promise.reject(new Error('Дата окончания не может быть раньше даты начала'));
              },
            }),
          ]}
        >
          <DatePicker style={{ width: '100%' }} disabledDate={isDisabledDate} />
        </Form.Item>
      </Form>
    </Modal>
  );
}
