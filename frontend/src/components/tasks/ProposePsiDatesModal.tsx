import { useEffect } from 'react';
import { Modal, Form, DatePicker, Alert, App } from 'antd';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import { useProposePsiDates } from '../../hooks/useTasks';
import { useNonWorkingDays } from '../../hooks/useCalendar';
import { getLocalizedError } from '../../constants/errorMessages';

const { RangePicker } = DatePicker;

interface ProposePsiDatesModalProps {
  open: boolean;
  taskId: string;
  currentStart: string | null;
  currentEnd: string | null;
  onClose: () => void;
}

interface PsiDatesFormValues {
  window?: [Dayjs, Dayjs] | null;
}

export default function ProposePsiDatesModal({
  open,
  taskId,
  currentStart,
  currentEnd,
  onClose,
}: ProposePsiDatesModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<PsiDatesFormValues>();
  const proposePsiDates = useProposePsiDates();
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
      if (!start || !end) return;
      await proposePsiDates.mutateAsync({
        id: taskId,
        data: {
          psiStartDate: start.format('YYYY-MM-DD'),
          psiEndDate: end.format('YYYY-MM-DD'),
        },
      });
      message.success('Даты ПСИ отправлены на согласование');
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getLocalizedError(error, 'Ошибка предложения дат ПСИ'));
    }
  };

  const handleCancel = () => {
    form.resetFields();
    onClose();
  };

  return (
    <Modal
      title="Предложить даты ПСИ"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={proposePsiDates.isPending}
      okText="Отправить"
      cancelText="Отмена"
      destroyOnHidden
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message="Даты ПСИ — ориентир, а не бронь"
        description="Менеджер приёмки согласует предложенные числа. Даты ПСИ не блокируют слоты календаря."
      />
      <Form<PsiDatesFormValues> form={form} layout="vertical">
        <Form.Item
          name="window"
          label="Предполагаемое окно ПСИ (рабочие дни)"
          rules={[{ required: true, message: 'Укажите даты ПСИ' }]}
        >
          <RangePicker
            style={{ width: '100%' }}
            format="DD.MM.YYYY"
            disabledDate={isDisabledDate}
          />
        </Form.Item>
      </Form>
    </Modal>
  );
}
