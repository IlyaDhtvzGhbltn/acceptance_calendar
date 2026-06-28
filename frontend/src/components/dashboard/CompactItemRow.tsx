import type { ReactNode } from 'react';
import { theme } from 'antd';

interface CompactItemRowProps {
  title: ReactNode;
  description?: ReactNode;
  extra?: ReactNode;
  onClick?: () => void;
}

// Компактная строка для второстепенных секций: № ГК + приглушённое описание в одну строку (+ доп. справа).
export default function CompactItemRow({ title, description, extra, onClick }: CompactItemRowProps) {
  const { token } = theme.useToken();

  return (
    <div
      onClick={onClick}
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 8,
        padding: '7px 0',
        borderTop: `1px solid ${token.colorSplit}`,
        cursor: onClick ? 'pointer' : undefined,
        fontSize: 13,
        minWidth: 0,
      }}
    >
      <span style={{ fontWeight: 600, flex: 'none' }}>{title}</span>
      {description != null && (
        <span
          style={{
            color: token.colorTextDescription,
            overflow: 'hidden',
            textOverflow: 'ellipsis',
            whiteSpace: 'nowrap',
            minWidth: 0,
          }}
        >
          {description}
        </span>
      )}
      {extra && <span style={{ flex: 'none', marginLeft: 'auto' }}>{extra}</span>}
    </div>
  );
}
