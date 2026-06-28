namespace AcceptanceSystem.Domain.Enums;

public enum SubTaskRole
{
    SRE = 1,
    Analyst = 2,
    ReleaseManager = 3,
    // Подзадача ПСИ: проводит МП-валидатор задачи; в автосоздание первого круга не входит.
    MP = 4
}
