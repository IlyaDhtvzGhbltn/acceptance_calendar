import { useEffect } from 'react';
import { Modal, Form, Input, Select, Checkbox, App } from 'antd';
import { useUpdateUser } from '../../hooks/useUsers';
import { userRoleLabels, isLeadEligibleRole } from '../../constants/labels';
import { getApiErrorCode } from '../../utils/apiError';
import { getLocalizedError } from '../../constants/errorMessages';
import type { UserDto, UserRole } from '../../api/types';

interface EditUserModalProps {
  open: boolean;
  user: UserDto | null;
  onClose: () => void;
}

interface EditUserFormValues {
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  isLead?: boolean;
}

const roleOptions = Object.entries(userRoleLabels).map(([value, label]) => ({ value, label }));

const activeOptions = [
  { value: true, label: 'Да' },
  { value: false, label: 'Нет' },
];

export default function EditUserModal({ open, user, onClose }: EditUserModalProps) {
  const { message } = App.useApp();
  const [form] = Form.useForm<EditUserFormValues>();
  const updateUser = useUpdateUser();
  const role = Form.useWatch('role', form);
  const isActive = Form.useWatch('isActive', form);

  useEffect(() => {
    if (user && open) {
      form.setFieldsValue({
        fullName: user.fullName,
        email: user.email,
        role: user.role,
        isActive: user.isActive,
        isLead: user.isLead,
      });
    }
  }, [user, open, form]);

  const handleOk = async () => {
    if (!user) return;

    try {
      const values = await form.validateFields();
      await updateUser.mutateAsync({ id: user.id, data: values });
      message.success('Пользователь обновлён');
      onClose();
    } catch (error) {
      if (error && typeof error === 'object' && 'errorFields' in error) return;
      if (getApiErrorCode(error) === 'User.EmailAlreadyExists') {
        form.setFields([{ name: 'email', errors: ['Этот email уже используется'] }]);
      } else {
        message.error(getLocalizedError(error, 'Ошибка обновления пользователя'));
      }
    }
  };

  return (
    <Modal
      title="Редактировать пользователя"
      open={open}
      onOk={handleOk}
      onCancel={onClose}
      confirmLoading={updateUser.isPending}
      okText="Сохранить"
      cancelText="Отмена"
    >
      <Form<EditUserFormValues> form={form} layout="vertical">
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
          name="role"
          label="Роль"
          rules={[{ required: true, message: 'Выберите роль' }]}
        >
          <Select options={roleOptions} />
        </Form.Item>
        <Form.Item
          name="isActive"
          label="Активен"
          rules={[{ required: true, message: 'Выберите статус' }]}
        >
          <Select options={activeOptions} />
        </Form.Item>
        {isLeadEligibleRole(role) && (
          <Form.Item
            name="isLead"
            valuePropName="checked"
            extra={!isActive ? 'Лидом может быть только активный пользователь' : undefined}
          >
            <Checkbox disabled={!isActive}>Главный по роли (лид)</Checkbox>
          </Form.Item>
        )}
      </Form>
    </Modal>
  );
}
