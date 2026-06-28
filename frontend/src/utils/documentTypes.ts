import type { DocumentTypeDto } from '../api/types';

// Применимость типа документа к типу ГК задачи (матрица справочника комплектности).
// Единый источник для фильтра применимых типов при загрузке/типизации файлов задачи.
export function isApplicableToKind(dt: DocumentTypeDto, kind?: string): boolean {
  if (kind === 'Modernization') return dt.usedInModernization;
  if (kind === 'Maintenance') return dt.usedInMaintenance;
  if (kind === 'MaintenanceAdaptive') return dt.usedInMaintenanceAdaptive;
  return false;
}
