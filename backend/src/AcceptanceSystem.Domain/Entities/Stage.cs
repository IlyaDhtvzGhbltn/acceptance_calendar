using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Domain.Events;

namespace AcceptanceSystem.Domain.Entities;

public class Stage : BaseEntity, IEventSource
{
    public Guid ContractId { get; private set; }
    public int OrderNumber { get; private set; }
    public string Name { get; private set; } = null!;
    public DateOnly? PlannedDate { get; private set; }
    public bool IsCompleted { get; private set; }

    public Contract Contract { get; private set; } = null!;
    public ICollection<AcceptanceTask> Tasks { get; private set; } = new List<AcceptanceTask>();

    // События закрытия этапа; инфраструктура сливает при SaveChanges (как Task/SubTask).
    // Статус (IsCompleted) — прямое поле, не проекция.
    private readonly List<AcceptanceEvent> _newEvents = new();

    private Stage() { }

    public static Stage Create(Guid contractId, int orderNumber, string name, DateOnly? plannedDate = null)
    {
        if (contractId == Guid.Empty)
            throw new DomainException("Contract is required.");

        if (orderNumber <= 0)
            throw new DomainException("Order number must be greater than zero.");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Stage name is required.");

        return new Stage
        {
            Id = Guid.NewGuid(),
            ContractId = contractId,
            OrderNumber = orderNumber,
            Name = name.Trim(),
            PlannedDate = plannedDate,
            IsCompleted = false
        };
    }

    public void Update(string name, DateOnly? plannedDate)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Stage name is required.");

        Name = name.Trim();
        PlannedDate = plannedDate;
    }

    public void MarkCompleted()
    {
        if (IsCompleted)
            throw new DomainException("Stage is already completed.");

        IsCompleted = true;
        _newEvents.Add(AcceptanceEvent.CreateForStage(Id, EventOutcome.StageCompleted));
    }

    public IReadOnlyList<AcceptanceEvent> DrainNewEvents()
    {
        var drained = new List<AcceptanceEvent>(_newEvents);
        _newEvents.Clear();
        return drained;
    }
}
