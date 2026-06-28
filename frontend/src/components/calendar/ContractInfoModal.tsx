import { Modal, Descriptions, Spin } from 'antd';
import { useContractInfoByTask } from '../../hooks/useCalendar';
import { contractKindLabels } from '../../constants/labels';
import { formatMoscowDateTime } from '../../utils/dateUtils';

interface ContractInfoModalProps {
  open: boolean;
  taskId: string | null;
  onClose: () => void;
}

export default function ContractInfoModal({ open, taskId, onClose }: ContractInfoModalProps) {
  const { data, isLoading } = useContractInfoByTask(open ? taskId : null);
  const contract = data?.data;

  return (
    <Modal
      title="Информация о контракте"
      open={open}
      onCancel={onClose}
      footer={null}
      destroyOnHidden
    >
      {isLoading ? (
        <Spin style={{ display: 'block', textAlign: 'center', padding: 32 }} />
      ) : contract ? (
        <Descriptions bordered column={1}>
          <Descriptions.Item label="Номер ГК">{contract.number}</Descriptions.Item>
          <Descriptions.Item label="Название системы">{contract.systemName}</Descriptions.Item>
          <Descriptions.Item label="Тип">
            {contractKindLabels[contract.kind] || contract.kind}
          </Descriptions.Item>
          <Descriptions.Item label="Владелец">{contract.ownerName}</Descriptions.Item>
          <Descriptions.Item label="Дата создания">
            {formatMoscowDateTime(contract.createdAt)}
          </Descriptions.Item>
          <Descriptions.Item label="Количество этапов">{contract.stagesCount}</Descriptions.Item>
        </Descriptions>
      ) : null}
    </Modal>
  );
}
