using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Application.Common.Extensions;

internal static class SubTaskRoleExtensions
{
    internal static UserRole ToUserRole(this SubTaskRole role) => role switch
    {
        SubTaskRole.SRE => UserRole.SRE,
        SubTaskRole.Analyst => UserRole.Analyst,
        SubTaskRole.ReleaseManager => UserRole.ReleaseManager,
        SubTaskRole.MP => UserRole.MP,
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };
}
