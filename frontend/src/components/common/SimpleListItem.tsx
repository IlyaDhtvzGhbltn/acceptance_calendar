import { theme } from 'antd';
import type { ReactNode } from 'react';

interface SimpleListItemProps {
  onClick?: () => void;
  avatar?: ReactNode;
  title: ReactNode;
  description?: ReactNode;
  extra?: ReactNode;
}

export default function SimpleListItem({ onClick, avatar, title, description, extra }: SimpleListItemProps) {
  const { token } = theme.useToken();

  return (
    <div
      onClick={onClick}
      style={{
        display: 'flex',
        alignItems: avatar ? 'flex-start' : 'center',
        padding: '12px 0',
        borderBottom: `1px solid ${token.colorSplit}`,
        cursor: onClick ? 'pointer' : undefined,
      }}
    >
      {avatar && <div style={{ marginInlineEnd: token.margin }}>{avatar}</div>}
      <div style={{ flex: 1, minWidth: 0 }}>
        <div>{title}</div>
        {description != null && (
          <div style={{ color: token.colorTextDescription, fontSize: token.fontSize }}>
            {description}
          </div>
        )}
      </div>
      {extra}
    </div>
  );
}
