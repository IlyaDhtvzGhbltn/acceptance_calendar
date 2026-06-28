import { Modal, Form, Input, Select, Checkbox, App } from 'antd';
import { useCreateUser } from '../../hooks/useUsers';
import { userRoleLabels, isLeadEligibleRole } from '../../constants/labels';
import { getApiErrorCode } from '../../utils/apiError';
import { getLocalizedError } from '../../constants/errorMessages';
import type { UserRole } from '../../api/types';

interface CreateUserModalProps {
  open: boolean;
  onClose: () => void;
}

interface CreateUserFormValues {
  fullName: string;
  email: string;
  password: string;
  role: UserRole;
  isLead?: boolean;
}

const roleOptions = Object.entries(userRoleLabels).map(([value, label]) => ({ value, label }));

export default function CreateUserModal({ open, onClose }: CreateUserModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<CreateUserFormValues>();
  const createUser = useCreateUser();
  const role = Form.useWatch('role', form);

  const handleOk = async () => {
    try {
      const values = await form.validateFields();
      await createUser.mutateAsync(values);
      message.success('Пользователь создан');
      onClose();
      form.resetFields();
    } catch (error) {
      // Ошибки валидации формы antd показывает сам — наружу не выносим.
      if (error && typeof error === 'object' && 'errorFields' in error) return;

      const code = getApiErrorCode(error);
      if (code === 'User.EmailAlreadyExists') {
        form.setFields([{ name: 'email', errors: ['Этот email уже используется'] }]);
      } else {
        message.error(getLocalizedError(error, 'Ошибка создания пользователя'));
      }
    }
  };

  const handleCancel = () => {
    onClose();
    form.resetFields();
  };

  return (
    <Modal
      title="Создать пользователя"
      open={open}
      onOk={handleOk}
      onCancel={handleCancel}
      confirmLoading={createUser.isPending}
      okText="Создать"
      cancelText="Отмена"
    >
      <Form<CreateUserFormValues>
        form={form}
        layout="vertical"
        initialValues={{ role: 'RP' as UserRole }}
      >
        <Form.Item
          name="fullName"
          label="ФИО"
          rules={[{ required: true, message: 'Введите ФИО' }]}
        >
          <Input />
        </Form.Item>
        <Form.Item
          name="email"
          label="Email"
          rules={[
            { required: true, message: 'Введите email' },
            { type: 'email', message: 'Некорректный формат email' },
          ]}
        >
          <Input />
        </Form.Item>
        <Form.Item
          name="password"
          label="Пароль"
          rules={[
            { required: true, message: 'Введите пароль' },
            { min: 8, message: 'Минимум 8 символов' },
            { pattern: /[A-Z]/, message: 'Нужна хотя бы одна заглавная буква' },
            { pattern: /[a-z]/, message: 'Нужна хотя бы одна строчная буква' },
            { pattern: /\d/, message: 'Нужна хотя бы одна цифра' },
          ]}
        >
          <Input.Password />
        </Form.Item>
        <Form.Item
          name="role"
          label="Роль"
          rules={[{ required: true, message: 'Выберите роль' }]}
        >
          <Select options={roleOptions} />
        </Form.Item>
        {isLeadEligibleRole(role) && (
          <Form.Item name="isLead" valuePropName="checked">
            <Checkbox>Главный по роли (лид)</Checkbox>
          </Form.Item>
        )}
      </Form>
    </Modal>
  );
}
