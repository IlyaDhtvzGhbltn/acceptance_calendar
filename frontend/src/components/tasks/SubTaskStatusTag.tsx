import StatusTag from '../common/StatusTag';
import { subTaskStatusLabels, subTaskStatusTones } from '../../constants/labels';

// Статус подзадачи — единый вид со всеми статусами (чип с точкой-индикатором).
export default function SubTaskStatusTag({ status }: { status: string }) {
  return <StatusTag tone={subTaskStatusTones[status]} label={subTaskStatusLabels[status] || status} />;
}
