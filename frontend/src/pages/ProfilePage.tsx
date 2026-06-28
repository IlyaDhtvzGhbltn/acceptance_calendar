import { useState } from 'react';
import { Card, Descriptions, Button, Form, Input, Space, Typography, App } from 'antd';
import { EditOutlined } from '@ant-design/icons';
import { useAuthStore } from '../stores/authStore';
import { useUpdateProfile } from '../hooks/useProfile';
import { formatMoscowDateTime } from '../utils/dateUtils';
import { getApiErrorCode } from '../utils/apiError';
import { getLocalizedError } from '../constants/errorMessages';
import { userRoleLabels } from '../constants/labels';
import PageHeader from '../components/common/PageHeader';

const { Title } = Typography;

interface ProfileFormValues {
  fullName: string;
  email: string;
}

export default function ProfilePage() {
  const { message } = App.useApp();
  const user = useAuthStore((s) => s.user);
  const [editing, setEditing] = useState(false);
  const [form] = Form.useForm<ProfileFormValues>();
  const updateProfile = useUpdateProfile();

  if (!user) return null;

  const startEditing = () => {
    form.setFieldsValue({ fullName: user.fullName, email: user.email });
    setEditing(true);
  };

  const cancelEditing = () => {
    setEditing(false);
    form.resetFields();
  };

  const onFinish = async (values: ProfileFormValues) => {
    try {
      await updateProfile.mutateAsync(values);
      message.success('Профиль обновлён');
      setEditing(false);
    } catch (error) {
      // axios бросает на 4xx → доменную ошибку ловим здесь (ветка success===false недостижима).
      if (getApiErrorCode(error) === 'User.EmailAlreadyExists') {
        form.setFields([{ name: 'email', errors: ['Этот email уже используется'] }]);
      } else {
        message.error(getLocalizedError(error, 'Ошибка обновления профиля'));
      }
    }
  };

  return (
    <div>
      <PageHeader title="Профиль" breadcrumb={[{ title: 'Профиль' }]} />

      <Card style={{ maxWidth: 600 }}>
        {!editing ? (
          <>
            <Descriptions column={1} bordered size="middle">
              <Descriptions.Item label="ФИО">{user.fullName}</Descriptions.Item>
              <Descriptions.Item label="Email">{user.email}</Descriptions.Item>
              <Descriptions.Item label="Роль">{userRoleLabels[user.role] || user.role}</Descriptions.Item>
              <Descriptions.Item label="Аккаунт создан">
                {formatMoscowDateTime(user.createdAt)}
              </Descriptions.Item>
            </Descriptions>
            <Button
              type="primary"
              icon={<EditOutlined />}
              onClick={startEditing}
              style={{ marginTop: 16 }}
            >
              Редактировать
            </Button>
          </>
        ) : (
          <Form<ProfileFormValues>
            form={form}
            layout="vertical"
            onFinish={onFinish}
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
            <Space>
              <Button type="primary" htmlType="submit" loading={updateProfile.isPending}>
                Сохранить
              </Button>
              <Button onClick={cancelEditing}>Отмена</Button>
            </Space>
          </Form>
        )}
      </Card>

      <Card style={{ maxWidth: 600, marginTop: 16 }}>
        <Title level={5}>Сменить пароль</Title>
        <Typography.Text type="secondary">
          Смена пароля будет доступна в следующей версии.
        </Typography.Text>
      </Card>
    </div>
  );
}
