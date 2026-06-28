using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Domain.Events;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Common.Persistence;

// Сливает резолюции доменных переходов задач/подзадач в DbSet до сохранения. Вызывается из SaveChanges
// обоих контекстов (prod + тест), чтобы запись шла в одной транзакции со сменой статуса (статус — их проекция).
public static class EventDraining
{
    // ProviderName InMemory-провайдера: на нём нет БД-генерации Sequence — проставляем вручную.
    private const string InMemoryProvider = "Microsoft.EntityFrameworkCore.InMemory";

    public static void Drain(IApplicationDbContext context, ICurrentUserService? currentUser)
    {
        var pending = ((DbContext)context).ChangeTracker.Entries()
            .Select(e => e.Entity)
            .OfType<IEventSource>()
            .SelectMany(source => source.DrainNewEvents())
            .ToList();

        if (pending.Count == 0)
            return;

        // На реляционной БД Sequence даёт нативная последовательность (атомарный nextval,
        // AcceptanceEventConfiguration) — конкурентные SaveChanges не сталкиваются. InMemory БД-генерацию
        // не поддерживает → монотонный порядок вручную: max сохранённых + 1 (CreatedAt не годится —
        // совпадает у резолюций одного SaveChanges).
        var inMemory = ((DbContext)context).Database.ProviderName == InMemoryProvider;
        var nextSequence = inMemory
            ? context.Events.Select(r => (long?)r.Sequence).Max() ?? 0
            : 0;

        foreach (var ev in pending)
        {
            if (inMemory)
                ev.SetSequence(++nextSequence);

            // Актор вердикта = текущий пользователь запроса (один на SaveChanges, общий для всех переходов).
            // Системные/фоновые переходы (активация по дате) идут без HTTP → актор пуст, что нормально:
            // тред показывает только Verdict-исходы из HTTP-контекста.
            if (currentUser is { UserId: var userId } && userId != Guid.Empty)
                ev.SetActor(userId, currentUser.Role);

            context.Events.Add(ev);
        }
    }
}
