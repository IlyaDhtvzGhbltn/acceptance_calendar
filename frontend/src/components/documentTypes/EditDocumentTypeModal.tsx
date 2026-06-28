import { useEffect } from 'react';
import { Modal, Form, App } from 'antd';
import { useUpdateDocumentType } from '../../hooks/useDocumentTypes';
import { getApiErrorMessage } from '../../utils/apiError';
import DocumentTypeFormFields from './DocumentTypeFormFields';
import type { DocumentTypeDto, UpdateDocumentTypeRequest } from '../../api/types';

interface EditDocumentTypeModalProps {
  open: boolean;
  documentType: DocumentTypeDto | null;
  onClose: () => void;
}

export default function EditDocumentTypeModal({ open, documentType, onClose }: EditDocumentTypeModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<UpdateDocumentTypeRequest>();
  const updateDocumentType = useUpdateDocumentType();

  useEffect(() => {
    if (documentType && open) {
      form.setFieldsValue({
        name: documentType.name,
        orderNumber: documentType.orderNumber,
        isActive: documentType.isActive,
        usedInModernization: documentType.usedInModernization,
        usedInMaintenance: documentType.usedInMaintenance,
        usedInMaintenanceAdaptive: documentType.usedInMaintenanceAdaptive,
        requiredForAnalyst: documentType.requiredForAnalyst,
        requiredForSre: documentType.requiredForSre,
        requiredForReleaseManager: documentType.requiredForReleaseManager,
      });
    }
  }, [documentType, open, form]);

  const handleOk = async () => {
    if (!documentType) return;

    try {
      const values = await form.validateFields();
      await updateDocumentType.mutateAsync({ id: documentType.id, data: values });
      message.success('Документ обновлён');
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка обновления документа'));
    }
  };

  return (
    <Modal
      title="Редактировать документ"
      open={open}
      onOk={handleOk}
      onCancel={() => { form.resetFields(); onClose(); }}
      confirmLoading={updateDocumentType.isPending}
      okText="Сохранить"
      cancelText="Отмена"
    >
      <Form<UpdateDocumentTypeRequest> form={form} layout="vertical">
        <DocumentTypeFormFields />
      </Form>
    </Modal>
  );
}
