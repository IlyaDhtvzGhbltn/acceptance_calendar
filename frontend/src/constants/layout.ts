// Высота «хрома» над рабочей поверхностью: шапка, крошки, PageHeader и отступы. Единый источник,
// чтобы полноэкранные поверхности не разъезжались — вычитают эту базу из 100vh плюс свои элементы.
export const PAGE_CHROME_HEIGHT = 260;

export const fullHeightScroll = (extraPx = 0): string =>
  `calc(100vh - ${PAGE_CHROME_HEIGHT + extraPx}px)`;
