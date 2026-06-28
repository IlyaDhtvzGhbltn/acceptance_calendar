import type { ReactNode } from 'react';
import { Card, theme } from 'antd';
import { tintedTagStyle } from '../../theme/statusTag';

interface SectionCardProps {
  color: string;
  title: string;
  count?: number | null;
  action?: ReactNode;
  // Узкая второстепенная секция: меньше заголовок/точка, счётчик — приглушённым числом, а не пилюлей.
  compact?: boolean;
  // Линия-разделитель под шапкой (для фокусной секции с полноширинными строками).
  divider?: boolean;
  bodyPadding?: string | number;
  isEmpty?: boolean;
  emptyText?: string;
  children?: ReactNode;
}

// Карточка-секция дашборда: шапка (точка-код + заголовок + счётчик + действие) и тело (строки/пусто).
export default function SectionCard({
  color,
  title,
  count,
  action,
  compact = false,
  divider = false,
  bodyPadding = 0,
  isEmpty = false,
  emptyText,
  children,
}: SectionCardProps) {
  const { token } = theme.useToken();
  const dotSize = compact ? 8 : 9;

  return (
    <Card style={{ borderRadius: 12 }} styles={{ body: { padding: 0 } }}>
      <div
        style={{
          display: 'flex',
          alignItems: 'center',
          gap: 10,
          padding: compact ? '14px 18px 10px' : '16px 18px',
          borderBottom: divider ? `1px solid ${token.colorSplit}` : undefined,
        }}
      >
        <span style={{ width: dotSize, height: dotSize, borderRadius: '50%', background: color, flex: 'none' }} />
        <span style={{ fontWeight: 600, fontSize: compact ? 14 : 15 }}>{title}</span>
        {count != null &&
          (compact ? (
            <span style={{ marginLeft: 'auto', color: token.colorTextDescription, fontSize: 13 }}>{count}</span>
          ) : (
            <span
              style={{
                ...tintedTagStyle(color),
                fontSize: 12,
                fontWeight: 600,
                borderRadius: 10,
                padding: '1px 9px',
              }}
            >
              {count}
            </span>
          ))}
        {action && <span style={{ marginLeft: 'auto' }}>{action}</span>}
      </div>

      {isEmpty ? (
        <div
          style={{
            padding: compact ? '6px 18px 16px' : 40,
            textAlign: 'center',
            color: token.colorTextDescription,
            fontSize: 13,
          }}
        >
          {emptyText}
        </div>
      ) : (
        <div style={{ padding: bodyPadding }}>{children}</div>
      )}
    </Card>
  );
}
