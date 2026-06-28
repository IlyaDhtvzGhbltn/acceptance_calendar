import { useState } from 'react';
import { Modal, Form, Input, Upload, Select, App } from 'antd';
import { InboxOutlined } from '@ant-design/icons';
import type { UploadFile } from 'antd';
import { useUploadAttachment } from '../../hooks/useAttachments';
import { useDocumentTypes } from '../../hooks/useDocumentTypes';
import { getApiErrorMessage } from '../../utils/apiError';
import { ALLOWED_EXTENSIONS, validateFile } from '../../utils/fileValidation';
import { isApplicableToKind } from '../../utils/documentTypes';

interface TaskRoundActionModalProps {
  open: boolean;
  taskId: string;
  // Владелец загружаемых файлов: задача (круг согласования) или подзадача (устранение мелкого).
  ownerType?: 'Task' | 'SubTask';
  // Вид ГК: задан только в переотправке — включает выбор типа документа на каждый файл.
  contractKind?: string;
  title: string;
  commentLabel: string;
  commentPlaceholder: string;
  okText: string;
  danger?: boolean;
  successMessage: string;
  errorMessage: string;
  submitting: boolean;
  submit: (taskId: string, comment: string, attachmentIds?: string[]) => Promise<unknown>;
  onClose: () => void;
}

interface FormValues {
  comment: string;
}

// Круг согласования задачи (отклонение/переотправка): обязательный комментарий + опц. файлы.
// Файлы грузятся как вложения задачи, их id уходят в submit и привязываются к записи истории (кругу).
export default function TaskRoundActionModal({
  open,
  taskId,
  ownerType = 'Task',
  contractKind,
  title,
  commentLabel,
  commentPlaceholder,
  okText,
  danger,
  successMessage,
  errorMessage,
  submitting,
  submit,
  onClose,
}: TaskRoundActionModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<FormValues>();
  const [fileList, setFileList] = useState<UploadFile[]>([]);
  const [fileTypes, setFileTypes] = useState<Record<string, string | undefined>>({});
  const uploadAttachment = useUploadAttachment();

  // Выбор типа документа на каждый файл доступен только при переданном виде ГК (переотправка).
  const showDocTypes = contractKind !== undefined;
  const { data: docTypesData, isLoading: docTypesLoading } = useDocumentTypes(open && showDocTypes);
  const typeOptions = showDocTypes
    ? (docTypesData?.data ?? [])
        .filter((dt) => dt.isActive && isApplicableToKind(dt, contractKind))
        .map((dt) => ({ value: dt.id, label: dt.name }))
    : [];

  const handleOk = async () => {
    try {
      const values = await form.validateFields();

      let attachmentIds: string[] | undefined;
      if (fileList.length > 0) {
        attachmentIds = [];
        for (const item of fileList) {
          const res = await uploadAttachment.mutateAsync({
            ownerType,
            ownerId: taskId,
            file: item.originFileObj as File,
            documentTypeId: fileTypes[item.uid],
          });
          if (res.success && res.data) attachmentIds.push(res.data.id);
          else throw new Error(res.error?.message ?? 'Ошибка загрузки файла');
        }
      }

      await submit(taskId, values.comment, attachmentIds);
      message.success(successMessage);
      handleClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      message.error(getApiErrorMessage(error, errorMessage));
    }
  };

  const handleClose = () => {
    form.resetFields();
    setFileList([]);
    setFileTypes({});
    onClose();
  };

  return (
    <Modal
      title={title}
      open={open}
      onOk={handleOk}
      onCancel={handleClose}
      confirmLoading={submitting || uploadAttachment.isPending}
      okText={okText}
      cancelText="Отмена"
      okButtonProps={{ danger }}
    >
      <Form<FormValues> form={form} layout="vertical">
        <Form.Item
          name="comment"
          label={commentLabel}
          rules={[
            { required: true, message: 'Заполните комментарий' },
            { max: 2000, message: 'Максимум 2000 символов' },
          ]}
        >
          <Input.TextArea rows={4} placeholder={commentPlaceholder} />
        </Form.Item>

        <Form.Item label="Файлы (необязательно)">
          <Upload.Dragger
            multiple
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
            onChange={({ fileList: list }) => {
              setFileList(list);
              // Чистим типы удалённых файлов, чтобы не отправить тип для отсутствующего uid.
              const uids = new Set(list.map((f) => f.uid));
              setFileTypes((prev) =>
                Object.fromEntries(Object.entries(prev).filter(([uid]) => uids.has(uid))),
              );
            }}
            itemRender={
              showDocTypes
                ? (originNode, file) => (
                    <div>
                      {originNode}
                      {/* Клик по селекту не должен открывать диалог выбора файла у Dragger. */}
                      <div onClick={(e) => e.stopPropagation()}>
                        <Select
                          size="small"
                          allowClear
                          showSearch
                          optionFilterProp="label"
                          loading={docTypesLoading}
                          notFoundContent={
                            docTypesLoading ? undefined : 'Нет применимых типов для вида работ ГК'
                          }
                          placeholder="Тип документа (необязательно)"
                          style={{ width: '100%', marginTop: 4 }}
                          value={fileTypes[file.uid]}
                          options={typeOptions}
                          onChange={(value) =>
                            setFileTypes((prev) => ({ ...prev, [file.uid]: value }))
                          }
                        />
                      </div>
                    </div>
                  )
                : undefined
            }
          >
            <p className="ant-upload-drag-icon">
              <InboxOutlined />
            </p>
            <p className="ant-upload-text">Нажмите или перетащите файлы</p>
            <p className="ant-upload-hint">
              Допустимые форматы: {ALLOWED_EXTENSIONS.join(', ')}. Макс. размер: 50 МБ
            </p>
          </Upload.Dragger>
        </Form.Item>
      </Form>
    </Modal>
  );
}
