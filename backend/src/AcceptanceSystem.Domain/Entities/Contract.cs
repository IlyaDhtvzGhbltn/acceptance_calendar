using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;
using AcceptanceSystem.Domain.Events;

namespace AcceptanceSystem.Domain.Entities;

public class Contract : BaseEntity, IEventSource
{
    public string Number { get; private set; } = null!;
    public string? EisLink { get; private set; }
    public string SystemName { get; private set; } = null!;
    public ContractKind Kind { get; private set; }
    public Guid OwnerId { get; private set; }
    public ContractStatus Status { get; private set; }

    public User Owner { get; private set; } = null!;
    public ICollection<Stage> Stages { get; private set; } = new List<Stage>();

    // События закрытия ГК, накопленные доменным переходом; инфраструктура сливает их при SaveChanges.
    private readonly List<AcceptanceEvent> _newEvents = new();

    private Contract() { }

    public static Contract Create(string number, string? eisLink, string systemName, ContractKind kind, Guid ownerId)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new DomainException("Contract number is required.");

        if (string.IsNullOrWhiteSpace(systemName))
            throw new DomainException("System name is required.");

        if (ownerId == Guid.Empty)
            throw new DomainException("Owner is required.");

        return new Contract
        {
            Id = Guid.NewGuid(),
            Number = number.Trim(),
            EisLink = eisLink?.Trim(),
            SystemName = systemName.Trim(),
            Kind = kind,
            OwnerId = ownerId,
            Status = ContractStatus.Open
        };
    }

    public void Update(string number, string? eisLink, string systemName, ContractKind kind)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new DomainException("Contract number is required.");

        if (string.IsNullOrWhiteSpace(systemName))
            throw new DomainException("System name is required.");

        Number = number.Trim();
        EisLink = eisLink?.Trim();
        SystemName = systemName.Trim();
        Kind = kind;
    }

    public void Close()
    {
        if (Status == ContractStatus.Closed)
            throw new DomainException("Contract is already closed.");

        Status = ContractStatus.Closed;
        _newEvents.Add(AcceptanceEvent.CreateForContract(Id, EventOutcome.ContractClosed));
    }

    public IReadOnlyList<AcceptanceEvent> DrainNewEvents()
    {
        var drained = new List<AcceptanceEvent>(_newEvents);
        _newEvents.Clear();
        return drained;
    }
}
