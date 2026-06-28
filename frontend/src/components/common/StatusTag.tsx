import { Tag } from 'antd';
import { tone as tones, type Tone } from '../../theme/tokens';

interface StatusTagProps {
  tone?: Tone;
  label: string;
}

// Чип статуса в стиле макета «новый вид»: светлая заливка + насыщенный текст + яркая точка-индикатор.
export default function StatusTag({ tone = tones.neutral, label }: StatusTagProps) {
  return (
    <Tag
      style={{
        color: tone.fg,
        background: tone.bg,
        borderColor: 'transparent',
        display: 'inline-flex',
        alignItems: 'center',
        gap: 6,
      }}
    >
      <span style={{ width: 6, height: 6, borderRadius: '50%', background: tone.dot, flex: 'none' }} />
      {label}
    </Tag>
  );
}
