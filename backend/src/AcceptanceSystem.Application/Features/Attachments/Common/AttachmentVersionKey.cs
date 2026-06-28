using System.Text.RegularExpressions;

namespace AcceptanceSystem.Application.Features.Attachments.Common;

// Ключ цепочки версий по имени файла: срезает «версионный хвост» исправленных файлов, чтобы новая
// редакция попала в цепочку оригинала: «договор»/«договор (1)»/«договор_2»/«договор_v2»/«договор испр»/
// «договор - копия» → один ключ. Расширение значимо: «договор.docx» ≠ «договор.pdf».
// Эвристика, не строгое равенство: «акт1» и «акт2» сольются ложно — осознанный компромисс варианта B.
// Зеркало на фронте — frontend/src/utils/fileVersionKey.ts; менять синхронно, наборы кейсов в тестах
// обеих сторон (AttachmentVersionKeyTests / fileVersionKey.test.ts) обязаны совпадать.
internal static class AttachmentVersionKey
{
    // Хвост базового имени (без расширения): словесная пометка с разделителем [+опц.число], скобочный
    // номер или число. Разделитель перед словом обязателен (иначе срезали бы окончания обычных слов),
    // перед числом опционален (ловит «договор2»).
    private static readonly Regex VersionSuffix = new(
        @"(?:[\s._\-]+(?:v|ver|вер|версия|version|ред|редакция|rev|edit|испр|исправлено|исправлена|исправленный|исправление|правка|правки|правлено|финал|финальный|финальная|итог|итоговый|итоговая|копия|copy|final|fix|fixed|new|новый|новая)\s*\d*|[\s._\-]*\(\d+\)|[\s._\-]*\d+)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // Голый 4-значный год (1900–2099) в конце — дата, не версия: «отчёт 2024» ≠ «отчёт 2025». Явные
    // пометки («версия 2024», «v2024») не затронуты — их режет словесная ветка VersionSuffix.
    private static readonly Regex BareYearTail = new(
        @"^[\s._\-]*(?:19|20)\d\d$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    internal static string NormalizeFileName(string originalName)
    {
        var trimmed = originalName.Trim();
        var ext = Path.GetExtension(trimmed).ToLowerInvariant();
        var baseName = Path.GetFileNameWithoutExtension(trimmed).Trim().ToLowerInvariant();

        // Срезаем хвост повторно (накопленные пометки «договор v2 испр»), пока база непуста. Index == 0
        // / пустой кандидат — имя само есть хвост («2», «(1)», «v2»): не трогаем, иначе «1.pdf» и
        // «2.pdf» схлопнулись бы в ключ «.pdf».
        while (true)
        {
            var match = VersionSuffix.Match(baseName);
            if (!match.Success || match.Index == 0)
                break;

            // Хвост — голый год: не версия, останавливаемся (всё левее тоже не трогаем).
            if (BareYearTail.IsMatch(match.Value))
                break;

            var candidate = baseName[..match.Index].TrimEnd(' ', '_', '-', '.');
            if (candidate.Length == 0)
                break;

            baseName = candidate;
        }

        return baseName + ext;
    }
}
