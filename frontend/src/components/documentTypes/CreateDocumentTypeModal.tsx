import { useEffect } from 'react';
import { Modal, Form, App } from 'antd';
import { useCreateDocumentType } from '../../hooks/useDocumentTypes';
import { getApiErrorMessage } from '../../utils/apiError';
import DocumentTypeFormFields from './DocumentTypeFormFields';
import type { CreateDocumentTypeRequest } from '../../api/types';

interface CreateDocumentTypeModalProps {
  open: boolean;
  onClose: () => void;
  nextOrderNumber: number;
}

export default function CreateDocumentTypeModal({ open, onClose, nextOrderNumber }: CreateDocumentTypeModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<CreateDocumentTypeRequest>();
  const createDocumentType = useCreateDocumentType();

  useEffect(() => {
    if (open) form.setFieldsValue({ orderNumber: nextOrderNumber });
  }, [open, nextOrderNumber, form]);

  const handleOk = async () => {
    try {
      const values = await form.validateFields();
      await createDocumentType.mutateAsync(values);
      message.success('Документ добавлен');
      onClose();
      form.resetFields();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка создания документа'));
    }
  };

  const handleCancel = () => {
    onClose();
    form.resetFields();
  };

  return (
    <Modal
      title="Добавить документ"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={createDocumentType.isPending}
      okText="Создать"
      cancelText="Отмена"
    >
      <Form<CreateDocumentTypeRequest>
        form={form}
        layout="vertical"
        initialValues={{
          isActive: true,
          orderNumber: nextOrderNumber,
          usedInModernization: false,
          usedInMaintenance: false,
          usedInMaintenanceAdaptive: false,
          requiredForAnalyst: false,
          requiredForSre: false,
          requiredForReleaseManager: false,
        }}
      >
        <DocumentTypeFormFields />
      </Form>
    </Modal>
  );
}
