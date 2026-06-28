// Ключ цепочки версий по имени файла — зеркало бэкенда (AttachmentVersionKey.NormalizeFileName).
// Срезает «версионный хвост» («договор (1)», «_v2», «испр» …), чтобы редакции легли в одну цепочку;
// расширение значимо. Логика и кейсы тестов обязаны совпадать с бэком.
const VERSION_SUFFIX =
  /(?:[\s._-]+(?:v|ver|вер|версия|version|ред|редакция|rev|edit|испр|исправлено|исправлена|исправленный|исправление|правка|правки|правлено|финал|финальный|финальная|итог|итоговый|итоговая|копия|copy|final|fix|fixed|new|новый|новая)\s*\d*|[\s._-]*\(\d+\)|[\s._-]*\d+)$/i;

// Голый 4-значный год (1900–2099) в конце — дата, а не версия: «отчёт 2024» ≠ «отчёт 2025».
// Явные пометки («версия 2024», «v2024») этим не затронуты — их режет VERSION_SUFFIX как версию.
const BARE_YEAR_TAIL = /^[\s._-]*(?:19|20)\d\d$/;

export function fileVersionKey(originalName: string): string {
  const trimmed = originalName.trim();
  const dot = trimmed.lastIndexOf('.');
  // Точка не в начале — иначе имя целиком (нет расширения), как Path.GetExtension на бэке.
  const ext = dot > 0 ? trimmed.slice(dot).toLowerCase() : '';
  let base = (dot > 0 ? trimmed.slice(0, dot) : trimmed).trim().toLowerCase();

  // Срезаем хвост, пока база непуста. Если имя — сам хвост («2», «(1)», «v2»),
  // не трогаем, иначе «1.pdf»/«2.pdf» слились бы.
  for (;;) {
    const match = VERSION_SUFFIX.exec(base);
    if (!match || match.index === 0) break;

    // Хвост — голый год: не версия, останавливаемся (всё левее тоже не трогаем).
    if (BARE_YEAR_TAIL.test(match[0])) break;

    const candidate = base.slice(0, match.index).replace(/[\s._-]+$/, '');
    if (candidate.length === 0) break;

    base = candidate;
  }

  return base + ext;
}
