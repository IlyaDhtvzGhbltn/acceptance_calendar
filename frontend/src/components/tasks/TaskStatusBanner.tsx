import { Alert, Space, Typography } from 'antd';
import StatusTag from '../common/StatusTag';
import { taskStatusLabels, taskStatusTones } from '../../constants/labels';
import { neutral } from '../../theme/tokens';

const { Text } = Typography;

interface TaskStatusBannerProps {
  status: string;
}

// Подписи для нейтральных/терминальных статусов — никто не ходит, баннер лишь поясняет фазу.
const neutralCaption: Record<string, string> = {
  Validated: 'Ожидает наступления плановой даты',
  Active: 'В работе у исполнителей',
  PsiScheduled: 'ПСИ запланировано',
  Completed: 'Этап принят',
  Cancelled: 'Задача отменена',
};

// Чей ход в жизненном цикле задачи: кто и что должен сделать сейчас.
// null — для нейтральных/терминальных статусов (баннер показывает только подпись).
function whoseTurn(status: string): { actor: string; action: string } | null {
  switch (status) {
    case 'PendingValidation':
      return { actor: 'Менеджер приёмки', action: 'согласовать даты или отклонить' };
    case 'ValidationRejected':
      return { actor: 'Руководитель проекта', action: 'переотправить с правками' };
    case 'Approved':
      return { actor: 'Менеджер приёмки', action: 'назначить подзадачи и раздать файлы' };
    case 'CommentsReview':
      return { actor: 'Менеджер приёмки', action: 'проверить замечания' };
    case 'HasComments':
      return { actor: 'Руководитель проекта', action: 'создать круг доработки' };
    case 'PsiPendingPlanning':
      return { actor: 'Руководитель проекта', action: 'предложить даты ПСИ' };
    case 'PsiDatesPendingValidation':
      return { actor: 'Менеджер приёмки', action: 'согласовать даты ПСИ' };
    default:
      return null;
  }
}

// Полоса «чей ход» в шапке карточки задачи: акцентная плашка для статусов, требующих действия;
// зелёная — для принятого этапа; приглушённая серая — для отменённых/ожидающих фаз.
export default function TaskStatusBanner({ status }: TaskStatusBannerProps) {
  const turn = whoseTurn(status);
  const statusTag = (
    <StatusTag tone={taskStatusTones[status]} label={taskStatusLabels[status] ?? status} />
  );

  if (turn) {
    return (
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message={
          <Space size="small" wrap>
            {statusTag}
            <span>
              Сейчас ход: <Text strong>{turn.actor}</Text> — {turn.action}
            </span>
          </Space>
        }
      />
    );
  }

  const caption = neutralCaption[status];
  const content = (
    <Space size="small" wrap>
      {statusTag}
      {caption && <Text type="secondary">{caption}</Text>}
    </Space>
  );

  // Принятый этап — зелёный успех; прочие нейтральные/терминальные — приглушённая серая плашка.
  if (status === 'Completed') {
    return <Alert type="success" showIcon style={{ marginBottom: 16 }} message={content} />;
  }

  return (
    <div
      style={{
        marginBottom: 16,
        padding: '8px 12px',
        background: neutral.bgLayout,
        border: `1px solid ${neutral.border}`,
        borderRadius: 8,
      }}
    >
      {content}
    </div>
  );
}
