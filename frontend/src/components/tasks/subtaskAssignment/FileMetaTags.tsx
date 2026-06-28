import { Tag } from 'antd';
import type { AttachmentDto } from '../../../api/types';
import { status } from '../../../theme/tokens';
import { tintedTagStyle } from '../../../theme/statusTag';

// Краткая роль загрузившего файл задачи (в userRoleLabels только полные подписи).
const ROLE_SHORT: Record<string, string> = { RP: 'РП', MP: 'МП' };

const tagStyle = { margin: 0, padding: '0 4px', fontSize: 11, lineHeight: '16px' } as const;

// Компактные бейджи файла задачи: версия, круг согласования, кто загрузил (РП/МП).
// Данные приходят для файлов задачи (ProjectTaskFilesAsync, V3.9).
export default function FileMetaTags({ file }: { file: AttachmentDto }) {
  return (
    <>
      <Tag style={{ ...tagStyle, ...tintedTagStyle(status.blue) }}>v{file.roundVersion ?? 1}</Tag>
      <Tag style={tagStyle}>#{file.iterationNumber ?? 1}</Tag>
      {file.uploaderRole && <Tag style={tagStyle}>{ROLE_SHORT[file.uploaderRole] ?? file.uploaderRole}</Tag>}
    </>
  );
}
