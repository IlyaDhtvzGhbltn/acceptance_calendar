import { useEffect } from 'react';
import { Modal, Form, DatePicker, Alert, App } from 'antd';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import { useUpdateDesiredWindow } from '../../hooks/useTasks';
import { useNonWorkingDays } from '../../hooks/useCalendar';
import { getLocalizedError } from '../../constants/errorMessages';

const { RangePicker } = DatePicker;

interface EditDesiredWindowModalProps {
  open: boolean;
  taskId: string;
  currentStart: string | null;
  currentEnd: string | null;
  onClose: () => void;
}

interface DesiredWindowFormValues {
  window?: [Dayjs, Dayjs] | null;
}

export default function EditDesiredWindowModal({
  open,
  taskId,
  currentStart,
  currentEnd,
  onClose,
}: EditDesiredWindowModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<DesiredWindowFormValues>();
  const updateDesiredWindow = useUpdateDesiredWindow();
  const { isDisabledDate } = useNonWorkingDays(currentStart ?? undefined);

  useEffect(() => {
    if (open) {
      form.setFieldsValue({
        window: currentStart && currentEnd ? [dayjs(currentStart), dayjs(currentEnd)] : null,
      });
    }
  }, [open, currentStart, currentEnd, form]);

  const handleOk = async () => {
    try {
      const values = await form.validateFields();
      const [start, end] = values.window ?? [];
      const bothSet = !!start && !!end;
      await updateDesiredWindow.mutateAsync({
        id: taskId,
        data: {
          desiredStartDate: bothSet ? start.format('YYYY-MM-DD') : null,
          desiredEndDate: bothSet ? end.format('YYYY-MM-DD') : null,
        },
      });
      message.success(bothSet ? 'Пожелание обновлено' : 'Пожелание очищено');
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getLocalizedError(error, 'Ошибка обновления пожелания'));
    }
  };

  const handleCancel = () => {
    form.resetFields();
    onClose();
  };

  return (
    <Modal
      title="Изменить пожелание по датам"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={updateDesiredWindow.isPending}
      okText="Сохранить"
      cancelText="Отмена"
      destroyOnHidden
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message="Окно — это пожелание, а не бронь"
        description="Менеджер приёмки увидит желаемые числа, но назначит фактические даты сам. Очистите поле, чтобы убрать пожелание."
      />
      <Form<DesiredWindowFormValues> form={form} layout="vertical">
        <Form.Item name="window" label="Желаемое окно приёмки (рабочие дни)">
          <RangePicker
            style={{ width: '100%' }}
            format="DD.MM.YYYY"
            disabledDate={isDisabledDate}
            allowEmpty={[true, true]}
          />
        </Form.Item>
      </Form>
    </Modal>
  );
}
