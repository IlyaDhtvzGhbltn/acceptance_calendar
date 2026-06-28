// Активный пункт меню — самый длинный ключ-префикс текущего пути: детальные
// маршруты (/tasks/123, /contracts/42) должны подсвечивать свой раздел реестра.
export function resolveActiveMenuKey(pathname: string, keys: string[]): string | undefined {
  const matches = keys.filter((key) => pathname === key || pathname.startsWith(`${key}/`));
  if (matches.length === 0) return undefined;
  return matches.reduce((longest, key) => (key.length > longest.length ? key : longest));
}
