import { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import PageHeader from '../components/common/PageHeader';
import {
  Tabs,
  Descriptions,
  Tag,
  Button,
  Space,
  Popconfirm,
  App,
} from 'antd';
import { EditOutlined, DeleteOutlined } from '@ant-design/icons';
import { useContract, useDeleteContract } from '../hooks/useContracts';
import { useAuthStore } from '../stores/authStore';
import { contractKindLabels, contractStatusLabels } from '../constants/labels';
import { status } from '../theme/tokens';
import { tintedTagStyle } from '../theme/statusTag';
import { formatMoscowDateTime } from '../utils/dateUtils';
import DetailQueryBoundary from '../components/common/DetailQueryBoundary';
import EditContractModal from '../components/contracts/EditContractModal';
import StagesTab from '../components/contracts/StagesTab';
import ContractFilesTab from '../components/contracts/ContractFilesTab';
import EventTimeline from '../components/common/EventTimeline';

export default function ContractDetailPage() {
  const { message } = App.useApp();
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const user = useAuthStore((s) => s.user);

  const { data, isLoading, error } = useContract(id ?? '');
  const deleteContract = useDeleteContract();

  const [editOpen, setEditOpen] = useState(false);

  if (isLoading || error || !data?.data) {
    return (
      <DetailQueryBoundary
        isLoading={isLoading}
        error={error}
        notFoundTitle="Контракт не найден"
        accessSubtitle="У вас нет прав для просмотра этого контракта"
        errorSubtitle="Не удалось загрузить данные контракта"
      />
    );
  }
  const contract = data.data;

  const canEdit =
    user?.role === 'MP' ||
    user?.role === 'Admin' ||
    (user?.role === 'RP' && user.id === contract.ownerId);

  const handleDelete = async () => {
    try {
      await deleteContract.mutateAsync(contract.id);
      message.success('Контракт удалён');
      navigate('/contracts');
    } catch {
      message.error('Ошибка удаления контракта');
    }
  };

  const tabItems = [
    {
      key: 'general',
      label: 'Общее',
      children: (
        <div>
          <Descriptions bordered column={1} style={{ marginBottom: 24 }}>
            <Descriptions.Item label="Номер">{contract.number}</Descriptions.Item>
            <Descriptions.Item label="ЕИС">
              {contract.eisLink ? (
                /^https?:\/\//i.test(contract.eisLink) ? (
                  <a href={contract.eisLink} target="_blank" rel="noopener noreferrer">
                    {contract.eisLink}
                  </a>
                ) : (
                  contract.eisLink
                )
              ) : (
                '—'
              )}
            </Descriptions.Item>
            <Descriptions.Item label="Система">{contract.systemName}</Descriptions.Item>
            <Descriptions.Item label="Тип">
              {contractKindLabels[contract.kind] ?? contract.kind}
            </Descriptions.Item>
            <Descriptions.Item label="Статус">
              <Tag style={tintedTagStyle(contract.status === 'Open' ? status.green : status.neutral)}>
                {contractStatusLabels[contract.status] ?? contract.status}
              </Tag>
            </Descriptions.Item>
            <Descriptions.Item label="Владелец">{contract.ownerName}</Descriptions.Item>
            <Descriptions.Item label="Дата создания">
              {formatMoscowDateTime(contract.createdAt)}
            </Descriptions.Item>
          </Descriptions>

          {canEdit && (
            <Space>
              <Button icon={<EditOutlined />} onClick={() => setEditOpen(true)}>
                Редактировать
              </Button>
              <Popconfirm
                title="Удалить контракт?"
                description="Это действие необратимо"
                onConfirm={handleDelete}
                okText="Удалить"
                cancelText="Отмена"
              >
                <Button danger icon={<DeleteOutlined />} loading={deleteContract.isPending}>
                  Удалить
                </Button>
              </Popconfirm>
            </Space>
          )}
        </div>
      ),
    },
    {
      key: 'stages',
      label: 'Этапы',
      children: <StagesTab contractId={contract.id} />,
    },
    {
      key: 'files',
      label: 'Файлы',
      children: <ContractFilesTab contractId={contract.id} />,
    },
    {
      key: 'history',
      label: 'История',
      children: <EventTimeline contractId={contract.id} />,
    },
  ];

  return (
    <div>
      <PageHeader
        title={`Контракт ${contract.number}`}
        breadcrumb={[
          { title: 'Контракты', to: '/contracts' },
          { title: `Контракт ${contract.number}` },
        ]}
      />

      <Tabs items={tabItems} />

      <EditContractModal
        open={editOpen}
        contract={contract}
        onClose={() => setEditOpen(false)}
      />
    </div>
  );
}
