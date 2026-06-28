import { useEffect, useMemo, useState } from 'react';
import { Modal, Form, DatePicker, Alert, Row, Col, Button, Typography, Spin, App } from 'antd';
import { AimOutlined } from '@ant-design/icons';
import dayjs from 'dayjs';
import type { Dayjs } from 'dayjs';
import { useApproveTask } from '../../hooks/useTasks';
import { useNonWorkingDays } from '../../hooks/useCalendar';
import { getLocalizedError } from '../../constants/errorMessages';
import { countWorkingDays } from '../../utils/dateUtils';
import AvailabilityCalendar from '../calendar/AvailabilityCalendar';

interface ApproveTaskModalProps {
  open: boolean;
  taskId: string;
  contractNumber: string;
  // Если МП задал даты при создании — предзаполняем их (иначе вводятся заново).
  initialStartDate?: string | null;
  initialEndDate?: string | null;
  // Окно-пожелание РП — показываем как ориентир и предзаполняем, если планов ещё нет.
  desiredStartDate?: string | null;
  desiredEndDate?: string | null;
  onClose: () => void;
}

interface ApproveFormValues {
  plannedStartDate: Dayjs;
  plannedEndDate: Dayjs;
}

interface Range {
  start: string;
  end: string;
}

export default function ApproveTaskModal({
  open,
  taskId,
  contractNumber,
  initialStartDate,
  initialEndDate,
  desiredStartDate,
  desiredEndDate,
  onClose,
}: ApproveTaskModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<ApproveFormValues>();
  const approveTask = useApproveTask();
  const { isDisabledDate, nonWorkingDays, bufferDays } = useNonWorkingDays(
    initialStartDate ?? desiredStartDate ?? undefined,
  );

  // Подсветка диапазона — производная от значений формы (единый источник), отдельного state нет.
  const watchedStart = Form.useWatch('plannedStartDate', form) as Dayjs | undefined;
  const watchedEnd = Form.useWatch('plannedEndDate', form) as Dayjs | undefined;
  const range = useMemo<Range | null>(
    () =>
      watchedStart && watchedEnd
        ? { start: watchedStart.format('YYYY-MM-DD'), end: watchedEnd.format('YYYY-MM-DD') }
        : null,
    [watchedStart, watchedEnd],
  );
  // Календарь монтируется только после полного открытия модалки (см. afterOpenChange).
  const [calendarMounted, setCalendarMounted] = useState(false);

  const hasWish = !!desiredStartDate && !!desiredEndDate;

  useEffect(() => {
    if (!open) return;
    // Приоритет — заранее заданные плановые даты; иначе предлагаем окно-пожелание РП.
    const prefillStart = initialStartDate ?? desiredStartDate;
    const prefillEnd = initialEndDate ?? desiredEndDate;
    if (prefillStart && prefillEnd) {
      form.setFieldsValue({ plannedStartDate: dayjs(prefillStart), plannedEndDate: dayjs(prefillEnd) });
    }
  }, [open, initialStartDate, initialEndDate, desiredStartDate, desiredEndDate, form]);

  // Выделение диапазона на календаре → поля формы (range пересчитается из них автоматически).
  const handleSelectRange = (start: string, end: string) => {
    form.setFieldsValue({ plannedStartDate: dayjs(start), plannedEndDate: dayjs(end) });
  };

  // Магнит: одним кликом принять окно-пожелание РП как плановые даты.
  const acceptWish = () => {
    if (!desiredStartDate || !desiredEndDate) return;
    handleSelectRange(desiredStartDate, desiredEndDate);
  };

  // Запрет выделения нерабочих/прошлых дней (повторяет семантику isDisabledDate для диапазона).
  const selectAllow = (startStr: string, endExclStr: string): boolean => {
    let cur = dayjs(startStr);
    const endExcl = dayjs(endExclStr);
    const today = dayjs().startOf('day');
    while (cur.isBefore(endExcl, 'day')) {
      if (cur.isBefore(today, 'day') || nonWorkingDays.has(cur.format('YYYY-MM-DD'))) return false;
      cur = cur.add(1, 'day');
    }
    return true;
  };

  const workingDaysCount = range ? countWorkingDays(range.start, range.end, nonWorkingDays) : 0;

  // Пересечение выбранного окна с буфером ±3 чужой задачи — мягкое предупреждение (для МП не блок).
  const bufferOverlap = useMemo(() => {
    if (!range) return false;
    let cur = dayjs(range.start);
    const end = dayjs(range.end);
    while (!cur.isAfter(end, 'day')) {
      if (bufferDays.has(cur.format('YYYY-MM-DD'))) return true;
      cur = cur.add(1, 'day');
    }
    return false;
  }, [range, bufferDays]);

  const outsideWindow =
    hasWish &&
    !!range &&
    (dayjs(range.start).isBefore(dayjs(desiredStartDate), 'day') ||
      dayjs(range.end).isAfter(dayjs(desiredEndDate), 'day'));

  const handleOk = async () => {
    try {
      const values = await form.validateFields();
      await approveTask.mutateAsync({
        id: taskId,
        data: {
          plannedStartDate: values.plannedStartDate.format('YYYY-MM-DD'),
          plannedEndDate: values.plannedEndDate.format('YYYY-MM-DD'),
        },
      });
      message.success('Задача согласована, даты назначены');
      handleClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getLocalizedError(error, 'Ошибка согласования задачи'));
    }
  };

  const handleClose = () => {
    form.resetFields();
    onClose();
  };

  return (
    <Modal
      title="Согласовать задачу"
      open={open}
      onOk={handleOk}
      onCancel={handleClose}
      confirmLoading={approveTask.isPending}
      okText="Согласовать"
      cancelText="Отмена"
      width={920}
      style={{ maxWidth: '95vw', top: 24 }}
      destroyOnHidden
      // Монтируем календарь только после полного открытия модалки — иначе FullCalendar
      // считает ширину по сжатому контейнеру и «скукоживается».
      afterOpenChange={setCalendarMounted}
    >
      <Row gutter={16}>
        <Col xs={24} lg={14} style={{ marginBottom: 16 }}>
          {calendarMounted ? (
            <AvailabilityCalendar
              interactive
              height={520}
              initialMonthOf={desiredStartDate ?? initialStartDate ?? undefined}
              highlightContractNumber={contractNumber}
              thisTaskWish={hasWish ? { start: desiredStartDate!, end: desiredEndDate! } : null}
              excludeWishId={taskId}
              selectedRange={range}
              onSelectRange={handleSelectRange}
              selectAllow={selectAllow}
            />
          ) : (
            <div style={{ height: 520, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
              <Spin />
            </div>
          )}
        </Col>

        <Col xs={24} lg={10}>
          {hasWish && (
            <Alert
              type="success"
              showIcon
              style={{ marginBottom: 12 }}
              message="Пожелание РП по датам"
              description={
                <>
                  РП предложил окно: {dayjs(desiredStartDate).format('DD.MM.YYYY')} —{' '}
                  {dayjs(desiredEndDate).format('DD.MM.YYYY')}
                  <Button
                    type="link"
                    size="small"
                    icon={<AimOutlined />}
                    onClick={acceptWish}
                    style={{ paddingLeft: 0, display: 'block' }}
                  >
                    Принять окно РП
                  </Button>
                </>
              }
            />
          )}

          <Form<ApproveFormValues> form={form} layout="vertical">
            <Form.Item
              name="plannedStartDate"
              label="Дата начала"
              rules={[{ required: true, message: 'Выберите дату начала' }]}
            >
              <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" disabledDate={isDisabledDate} />
            </Form.Item>
            <Form.Item
              name="plannedEndDate"
              label="Дата окончания"
              dependencies={['plannedStartDate']}
              rules={[
                { required: true, message: 'Выберите дату окончания' },
                ({ getFieldValue }) => ({
                  validator(_, value) {
                    const startValue = getFieldValue('plannedStartDate');
                    if (!value || !startValue || value.isSameOrAfter(startValue, 'day')) {
                      return Promise.resolve();
                    }
                    return Promise.reject(new Error('Дата окончания не может быть раньше даты начала'));
                  },
                }),
              ]}
            >
              <DatePicker style={{ width: '100%' }} format="DD.MM.YYYY" disabledDate={isDisabledDate} />
            </Form.Item>
          </Form>

          {range && (
            <Typography.Text type="secondary" style={{ display: 'block', marginBottom: 16 }}>
              Рабочих дней в выбранном окне: <b>{workingDaysCount}</b>
            </Typography.Text>
          )}

          {bufferOverlap && (
            <Alert
              type="warning"
              showIcon
              style={{ marginBottom: 16 }}
              message="Пересечение с буфером ±3"
              description="Выбранное окно задевает буфер чужой задачи. Для менеджера это допустимо — проверьте загрузку календаря."
            />
          )}

          {outsideWindow && (
            <Alert
              type="warning"
              showIcon
              style={{ marginBottom: 16 }}
              message="Даты вне пожелания РП"
              description="Выбранные даты выходят за желаемое окно. Это допустимо — пожелание не обязательно."
            />
          )}
        </Col>
      </Row>
    </Modal>
  );
}
