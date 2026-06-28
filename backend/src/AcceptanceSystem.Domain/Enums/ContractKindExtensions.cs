namespace AcceptanceSystem.Domain.Enums;

public static class ContractKindExtensions
{
    // ПСИ нужен Модернизации и адаптационному сопровождению; обычное сопровождение — нет.
    public static bool RequiresPsi(this ContractKind kind)
        => kind is ContractKind.Modernization or ContractKind.MaintenanceAdaptive;
}
