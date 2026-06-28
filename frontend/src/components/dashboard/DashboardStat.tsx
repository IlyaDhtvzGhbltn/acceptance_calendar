import { Card, Statistic, theme } from 'antd';
import { status } from '../../theme/tokens';

interface DashboardStatProps {
  label: string;
  value: number;
  color?: string;
  // Подпись у числа: «N просрочено» (danger) / «пусто» (muted).
  note?: string;
  noteTone?: 'danger' | 'muted';
  precision?: number;
  onClick?: () => void;
}

// KPI-плитка дашборда: цветная точка-код + подпись + крупное число + заметка. Кликабельна при onClick.
export default function DashboardStat({
  label,
  value,
  color,
  note,
  noteTone = 'muted',
  precision,
  onClick,
}: DashboardStatProps) {
  const { token } = theme.useToken();
  const noteColor = noteTone === 'danger' ? status.red : token.colorTextDescription;

  return (
    <Card
      hoverable={!!onClick}
      onClick={onClick}
      style={{ borderRadius: 12, height: '100%' }}
      styles={{ body: { padding: '16px 18px' } }}
    >
      <Statistic
        title={
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 8 }}>
            {color && (
              <span
                style={{ width: 8, height: 8, borderRadius: '50%', background: color, flex: 'none' }}
              />
            )}
            {label}
          </span>
        }
        value={value}
        precision={precision}
        valueStyle={{ fontSize: 30, fontWeight: 600, lineHeight: 1.1 }}
        suffix={note ? <span style={{ fontSize: 12, color: noteColor }}>{note}</span> : undefined}
      />
    </Card>
  );
}
