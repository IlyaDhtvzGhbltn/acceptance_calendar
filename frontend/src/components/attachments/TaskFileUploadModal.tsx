import { useState } from 'react';
import { Modal, Form, Select, Upload, App } from 'antd';
import { InboxOutlined } from '@ant-design/icons';
import type { UploadFile } from 'antd';
import { useUploadAttachment } from '../../hooks/useAttachments';
import { useDocumentTypes } from '../../hooks/useDocumentTypes';
import { getApiErrorMessage } from '../../utils/apiError';
import { ALLOWED_EXTENSIONS, validateFile } from '../../utils/fileValidation';
import { isApplicableToKind } from '../../utils/documentTypes';

interface TaskFileUploadModalProps {
  open: boolean;
  taskId: string;
  contractKind?: string;
  onClose: () => void;
}

interface FormValues {
  documentTypeId?: string;
}

// Загрузка файла задачи с необязательным указанием типа документа: версии во вкладке «Файлы»
// группируются по типу (а без типа — по имени файла).
export default function TaskFileUploadModal({ open, taskId, contractKind, onClose }: TaskFileUploadModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<FormValues>();
  const uploadAttachment = useUploadAttachment();
  const { data: docTypesData } = useDocumentTypes(open);
  const [fileList, setFileList] = useState<UploadFile[]>([]);

  const typeOptions = (docTypesData?.data ?? [])
    .filter((dt) => dt.isActive && isApplicableToKind(dt, contractKind))
    .map((dt) => ({ value: dt.id, label: dt.name }));

  const handleOk = async () => {
    try {
      const values = await form.validateFields();

      if (fileList.length === 0) {
        message.warning('Выберите файл для загрузки');
        return;
      }

      const file = fileList[0].originFileObj as File;

      const response = await uploadAttachment.mutateAsync({
        ownerType: 'Task',
        ownerId: taskId,
        file,
        documentTypeId: values.documentTypeId,
      });

      if (response.success) {
        message.success('Файл загружен');
        handleClose();
      } else {
        message.error(response.error?.message || 'Ошибка загрузки файла');
      }
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, 'Ошибка загрузки файла'));
    }
  };

  const handleClose = () => {
    onClose();
    form.resetFields();
    setFileList([]);
  };

  return (
    <Modal
      title="Загрузить файл"
      open={open}
      onOk={handleOk}
      onCancel={handleClose}
      confirmLoading={uploadAttachment.isPending}
      okText="Загрузить"
      cancelText="Отмена"
    >
      <Form<FormValues> form={form} layout="vertical">
        <Form.Item
          name="documentTypeId"
          label="Тип документа"
          tooltip="Версии группируются по типу документа; без типа — по имени файла"
        >
          <Select
            allowClear
            showSearch
            optionFilterProp="label"
            placeholder="Без типа"
            options={typeOptions}
          />
        </Form.Item>

        <Form.Item label="Файл" required>
          <Upload.Dragger
            fileList={fileList}
            beforeUpload={(file) => {
              const validationError = validateFile(file);
              if (validationError) {
                message.error(validationError);
                return Upload.LIST_IGNORE;
              }
              return false;
            }}
            onChange={({ fileList: list }) => setFileList(list.slice(-1))}
            maxCount={1}
          >
            <p className="ant-upload-drag-icon">
              <InboxOutlined />
            </p>
            <p className="ant-upload-text">Нажмите или перетащите файл</p>
            <p className="ant-upload-hint">
              Допустимые форматы: {ALLOWED_EXTENSIONS.join(', ')}. Макс. размер: 50 МБ
            </p>
          </Upload.Dragger>
        </Form.Item>
      </Form>
    </Modal>
  );
}
