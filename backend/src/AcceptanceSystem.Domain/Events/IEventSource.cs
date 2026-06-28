using AcceptanceSystem.Domain.Entities;

namespace AcceptanceSystem.Domain.Events;

// Агрегат, накапливающий резолюции доменными переходами; инфраструктура (SaveChanges)
// сливает их в БД через EventDraining.
public interface IEventSource
{
    IReadOnlyList<AcceptanceEvent> DrainNewEvents();
}
