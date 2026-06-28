import StatusTag from '../common/StatusTag';
import { taskStatusLabels, taskStatusTones } from '../../constants/labels';

export default function TaskStatusTag({ status }: { status: string }) {
  return <StatusTag tone={taskStatusTones[status]} label={taskStatusLabels[status] || status} />;
}
