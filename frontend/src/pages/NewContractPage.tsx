import { useNavigate } from 'react-router-dom';
import PageHeader from '../components/common/PageHeader';
import { Typography, Card, Form, Input, Select, Button, DatePicker, Space, App } from 'antd';
import { PlusOutlined, MinusCircleOutlined } from '@ant-design/icons';
import { useCreateContract } from '../hooks/useContracts';
import { contractKindLabels } from '../constants/labels';
import { getApiErrorCode } from '../utils/apiError';
import { getLocalizedError } from '../constants/errorMessages';
import type { ContractKind } from '../api/types';
import type { Dayjs } from 'dayjs';

const { Title } = Typography;

interface StageFormItem {
  name: string;
  plannedDate: Dayjs | null;
}

interface NewContractFormValues {
  number: string;
  eisLink: string;
  systemName: string;
  kind: ContractKind;
  stages: StageFormItem[];
}

const kindOptions = Object.entries(contractKindLabels).map(([value, label]) => ({ value, label }));

export default function NewContractPage() {
  const { message } = App.useApp();
  const navigate = useNavigate();
  const [form] = Form.useForm<NewContractFormValues>();
  const createContract = useCreateContract();

  const handleSubmit = async () => {
    try {
      const values = await form.validateFields();

      const payload = {
        number: values.number,
        eisLink: values.eisLink || null,
        systemName: values.systemName,
        kind: values.kind,
        stages: values.stages.map((s) => ({
          name: s.name,
          plannedDate: s.plannedDate ? s.plannedDate.format('YYYY-MM-DD') : null,
        })),
      };

      const response = await createContract.mutateAsync(payload);
      message.success('Контракт создан');
      if (response.data) navigate(`/contracts/${response.data.id}`);
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      if (getApiErrorCode(error) === 'Contract.NumberAlreadyExists') {
        form.setFields([{ name: 'number', errors: ['Контракт с таким номером уже существует'] }]);
      } else {
        message.error(getLocalizedError(error, 'Ошибка создания контракта'));
      }
    }
  };

  return (
    <div>
      <PageHeader
        title="Новый контракт"
        breadcrumb={[{ title: 'Контракты', to: '/contracts' }, { title: 'Новый контракт' }]}
      />

      <Card style={{ maxWidth: 700 }}>
        <Form<NewContractFormValues>
          form={form}
          layout="vertical"
          initialValues={{ stages: [{ name: '', plannedDate: null }] }}
        >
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
            <Select options={kindOptions} placeholder="Выберите тип" />
          </Form.Item>

          <Title level={5} style={{ marginBottom: 16 }}>Этапы</Title>

          <Form.List
            name="stages"
            rules={[
              {
                validator: async (_, stages) => {
                  if (!stages || stages.length < 1) {
                    return Promise.reject(new Error('Добавьте хотя бы один этап'));
                  }
                },
              },
            ]}
          >
            {(fields, { add, remove }, { errors }) => (
              <>
                {fields.map(({ key, name, ...restField }) => (
                  <Space key={key} style={{ display: 'flex', marginBottom: 8 }} align="baseline">
                    <Form.Item
                      {...restField}
                      name={[name, 'name']}
                      rules={[{ required: true, message: 'Введите название этапа' }]}
                    >
                      <Input placeholder="Название этапа" style={{ width: 300 }} />
                    </Form.Item>
                    <Form.Item {...restField} name={[name, 'plannedDate']}>
                      <DatePicker placeholder="Плановая дата" />
                    </Form.Item>
                    {fields.length > 1 && (
                      <MinusCircleOutlined onClick={() => remove(name)} />
                    )}
                  </Space>
                ))}
                <Form.Item>
                  <Button type="dashed" onClick={() => add()} icon={<PlusOutlined />}>
                    Добавить этап
                  </Button>
                  <Form.ErrorList errors={errors} />
                </Form.Item>
              </>
            )}
          </Form.List>

          <Form.Item>
            <Space>
              <Button
                type="primary"
                onClick={handleSubmit}
                loading={createContract.isPending}
              >
                Создать
              </Button>
              <Button onClick={() => navigate('/contracts')}>Отмена</Button>
            </Space>
          </Form.Item>
        </Form>
      </Card>
    </div>
  );
}
