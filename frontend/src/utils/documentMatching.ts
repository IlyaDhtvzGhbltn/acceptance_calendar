import type { DocumentTypeDto } from '../api/types';

// Документ требуется проверяющей ролью (матрица справочника) — основа автоподсказки раздачи файлов.
export function isRequiredForRole(dt: DocumentTypeDto | undefined, role: string): boolean {
  if (!dt) return false;
  if (role === 'Analyst') return dt.requiredForAnalyst;
  if (role === 'SRE') return dt.requiredForSre;
  if (role === 'ReleaseManager') return dt.requiredForReleaseManager;
  return false;
}
