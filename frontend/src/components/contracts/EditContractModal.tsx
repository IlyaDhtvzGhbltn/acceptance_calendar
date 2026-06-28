import { useEffect } from 'react';
import { Modal, Form, Input, Select, App } from 'antd';
import { useUpdateContract } from '../../hooks/useContracts';
import { contractKindLabels } from '../../constants/labels';
import { getApiErrorCode } from '../../utils/apiError';
import { getLocalizedError } from '../../constants/errorMessages';
import type { ContractDetailDto, ContractKind } from '../../api/types';

interface EditContractModalProps {
  open: boolean;
  contract: ContractDetailDto | null;
  onClose: () => void;
}

interface EditContractFormValues {
  number: string;
  eisLink: string;
  systemName: string;
  kind: ContractKind;
}

const kindOptions = Object.entries(contractKindLabels).map(([value, label]) => ({ value, label }));

export default function EditContractModal({ open, contract, onClose }: EditContractModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<EditContractFormValues>();
  const updateContract = useUpdateContract();

  useEffect(() => {
    if (contract && open) {
      form.setFieldsValue({
        number: contract.number,
        eisLink: contract.eisLink ?? '',
        systemName: contract.systemName,
        kind: contract.kind as ContractKind,
      });
    }
  }, [contract, open, form]);

  const handleOk = async () => {
    if (!contract) return;

    try {
      const values = await form.validateFields();

      const payload = {
        number: values.number,
        eisLink: values.eisLink || null,
        systemName: values.systemName,
        kind: values.kind,
      };

      await updateContract.mutateAsync({ id: contract.id, data: payload });
      message.success('Контракт обновлён');
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      if (getApiErrorCode(error) === 'Contract.NumberAlreadyExists') {
        form.setFields([{ name: 'number', errors: ['Контракт с таким номером уже существует'] }]);
      } else {
        message.error(getLocalizedError(error, 'Ошибка обновления контракта'));
      }
    }
  };

  return (
    <Modal
      title="Редактировать контракт"
      open={open}
      onOk={handleOk}
      onCancel={() => { form.resetFields(); onClose(); }}
      confirmLoading={updateContract.isPending}
      okText="Сохранить"
      cancelText="Отмена"
    >
      <Form<EditContractFormValues> form={form} layout="vertical">
        <Form.Item
          name="number"
          label="Номер контракта"
          rules={[{ required: true, message: 'Введите номер контракта' }]}
        >
          <Input />
        </Form.Item>
        <Form.Item name="eisLink" label="Ссылка на ЕИС">
          <Input placeholder="https://..." />
        </Form.Item>
        <Form.Item
          name="systemName"
          label="Наименование системы"
          rules={[{ required: true, message: 'Введите наименование системы' }]}
        >
          <Input />
        </Form.Item>
        <Form.Item
          name="kind"
          label="Тип контракта"
          rules={[{ required: true, message: 'Выберите тип контракта' }]}
        >
          <Select options={kindOptions} />
        </Form.Item>
      </Form>
    </Modal>
  );
}
