import type { CSSProperties } from 'react';
import { status } from './tokens';

// Tinted-тег: мягкая заливка + читаемый тёмный текст того же оттенка, без рамки — спокойный
// плоский чип вместо «леденцовой» заливки <Tag color={hex}>. hex из карт статусов (constants/labels.ts).
export function tintedTagStyle(hex?: string): CSSProperties {
  const c = hex && hex.startsWith('#') ? hex : status.neutral;
  return {
    color: c,
    background: `${c}14`, // ~8%
    borderColor: 'transparent',
  };
}
