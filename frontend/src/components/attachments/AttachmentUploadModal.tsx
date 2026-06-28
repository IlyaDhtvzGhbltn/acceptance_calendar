import { useState } from 'react';
import { Modal, Form, Select, Upload, App } from 'antd';
import { InboxOutlined } from '@ant-design/icons';
import type { UploadFile } from 'antd';
import { useUploadAttachment } from '../../hooks/useAttachments';
import { fileKindLabels } from '../../constants/labels';
import { getApiErrorMessage } from '../../utils/apiError';
import { ALLOWED_EXTENSIONS, validateFile } from '../../utils/fileValidation';
import type { AttachmentOwnerType, FileKind } from '../../api/types';

interface AttachmentUploadModalProps {
  open: boolean;
  ownerType: AttachmentOwnerType;
  ownerId: string;
  withKind: boolean;
  onClose: () => void;
}

interface UploadFormValues {
  kind?: FileKind;
}

const kindOptions = Object.entries(fileKindLabels).map(([value, label]) => ({ value, label }));

export default function AttachmentUploadModal({
  open,
  ownerType,
  ownerId,
  withKind,
  onClose,
}: AttachmentUploadModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<UploadFormValues>();
  const uploadAttachment = useUploadAttachment();
  const [fileList, setFileList] = useState<UploadFile[]>([]);

  const handleOk = async () => {
    try {
      const values = await form.validateFields();

      if (fileList.length === 0) {
        message.warning('Выберите файл для загрузки');
        return;
      }

      const file = fileList[0].originFileObj as File;

      const response = await uploadAttachment.mutateAsync({
        ownerType,
        ownerId,
        file,
        kind: withKind ? values.kind : undefined,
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
      <Form<UploadFormValues> form={form} layout="vertical">
        {withKind && (
          <Form.Item
            name="kind"
            label="Тип документа"
            rules={[{ required: true, message: 'Выберите тип документа' }]}
          >
            <Select options={kindOptions} placeholder="Выберите тип" />
          </Form.Item>
        )}

        <Form.Item label="Файл" required>
          <Upload.Dragger
            fileList={fileList}
            // Валидируем и буферизуем (antd проставит originFileObj в onChange); грузим по кнопке.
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
