// Дизайн-токены «Приёмка»: корпоративный зелёный поверх Ant Design.
// Единственный источник палитры — отсюда тянут и тема AntD (antdTheme.ts),
// и карты цветов статусов (constants/labels.ts). Не дублировать цвета по месту.

// Фирменная зелёная шкала (Sber-зелёный как базовый акцент).
export const brand = {
  green50: '#EAF7EC',
  green100: '#CDEDD3',
  green200: '#A6DFB1',
  green300: '#74CB86',
  green400: '#45B85F',
  green500: '#21A038', // акцент: заливки, активные состояния, кнопки
  green600: '#1A8A2F', // нажатие / активное состояние
  green700: '#15803D', // зелёный текст и ссылки — читаемый на белом (AA)
  greenHover: '#2DB54A',
} as const;

// Сайдбар — глубокий нейтральный графит (без зелёного подтона: тёмно-зелёный
// читался «болотным»). Зелёный остаётся только в активном пункте — так он ярче.
export const sidebar = {
  bg: '#121821',
  bgTrigger: '#0D1117',
  itemColor: 'rgba(255, 255, 255, 0.72)',
  itemHover: '#FFFFFF',
  itemHoverBg: 'rgba(255, 255, 255, 0.08)',
  itemSelectedBg: '#1A8A2F',
  itemSelectedColor: '#FFFFFF',
} as const;

// Нейтрали с лёгким зелёным подтоном — чтобы белый и зелёный были одной семьёй.
export const neutral = {
  ink: '#000000', // основной текст
  bgLayout: '#F4F7F5', // фон страницы (зелёно-серый, не синий)
  bgContainer: '#FFFFFF',
  border: '#E3E8E5',
  borderSoft: '#EDF1EF',
  tableHeader: '#F0F4F2',
} as const;

// Семантические оттенки статусов: тёмные под белый текст (AA), годятся и заливкой, и тегами.
// Иерархия: тёплые = «нужно действие», синий = информация, зелёный = здоровое,
// фиолетовая = ПСИ (темнеет к завершению), серые = терминальные.
export const status = {
  amber: '#B45309', // ожидает валидации
  orange: '#C2410C', // проверка замечаний / доработка
  rose: '#BE123C', // есть замечания (тёмный — для баров Ганта/роадмапа с белым текстом)
  teal: '#0F766E', // ожидает раздачи
  blue: '#1D4ED8', // валидирована
  green: '#15803D', // активна / здоровое
  red: '#B91C1C', // отклонена
  violet1: '#7C3AED', // ПСИ: планирование дат
  violet2: '#6D28D9', // ПСИ: даты на согласовании
  violet3: '#5B21B6', // ПСИ: назначено
  doneGrey: '#4F6B5A', // завершена
  voidGrey: '#78827B', // отменена
  neutral: '#8A988F', // фолбэк для неизвестного статуса
} as const;

export interface Tone {
  bg: string;
  fg: string;
  dot: string;
}

// Палитра статус-чипов: тройка = ступени одной шкалы (bg=Soft, fg=Text тёмный-AA, dot=Solid).
// HUE совпадает с status.* того же смысла — чип, точка дашборда и бар Ганта одного статуса
// одного тона, различаются лишь ступенью.
export const tone = {
  green: { bg: '#EAF7EC', fg: '#15803D', dot: '#21A038' }, // бренд-якорь
  gold: { bg: '#FEF3C7', fg: '#B45309', dot: '#F59E0B' },
  orange: { bg: '#FFEDD5', fg: '#C2410C', dot: '#F97316' },
  red: { bg: '#FEE2E2', fg: '#B91C1C', dot: '#EF4444' },
  rose: { bg: '#FFE4E6', fg: '#BE123C', dot: '#F43F5E' }, // есть замечания
  blue: { bg: '#DBEAFE', fg: '#1D4ED8', dot: '#3B82F6' },
  purple: { bg: '#EDE9FE', fg: '#5B21B6', dot: '#7C3AED' },
  cyan: { bg: '#CCFBF1', fg: '#0F766E', dot: '#14B8A6' },
  grey: { bg: '#EEF2F0', fg: '#475569', dot: '#64748B' },
  greyMuted: { bg: '#EEF2F0', fg: '#64748B', dot: '#94A3B8' },
  neutral: { bg: '#EEF2F0', fg: status.neutral, dot: status.neutral },
} as const;

// Календарь: нейтральные фоновые слоты (выходной/праздник не «красный»=ошибка) и контекст
// согласования. sameContract/selectedRange живут здесь, чтобы не плодить хардкоды в компонентах.
export const calendar = {
  slotWeekend: 'rgba(100,116,139,0.08)',
  slotHoliday: 'rgba(100,116,139,0.14)',
  slotBlocked: 'rgba(100,116,139,0.16)',
  slotBooked: 'rgba(100,116,139,0.10)',
  sameContract: tone.orange.dot, // левый бар «тот же ГК»
  selectedRange: 'rgba(33,160,56,0.20)', // выбор диапазона — бренд-affordance, не статус
} as const;

export const fontStack =
  "'Inter Variable', 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif";
