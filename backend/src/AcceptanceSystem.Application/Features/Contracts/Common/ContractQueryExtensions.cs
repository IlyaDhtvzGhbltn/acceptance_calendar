using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Features.Stages.Common;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.Contracts.Common;

internal static class ContractQueryExtensions
{
    internal static async Task<ContractDto> ProjectContractDtoAsync(
        this IApplicationDbContext context, Guid contractId, CancellationToken ct) =>
        await context.Contracts.AsNoTracking()
            .Where(c => c.Id == contractId)
            .Select(c => new ContractDto(
                c.Id, c.Number, c.EisLink, c.SystemName,
                c.Kind.ToString(), c.Status.ToString(),
                c.Owner.FullName, c.Stages.Count, c.CreatedAt))
            .FirstAsync(ct);

    internal static async Task<ContractDetailDto> ProjectContractDetailDtoAsync(
        this IApplicationDbContext context, Guid contractId, CancellationToken ct)
    {
        var contract = await context.Contracts.AsNoTracking()
            .Where(c => c.Id == contractId)
            .Select(c => new ContractDetailDto(
                c.Id, c.Number, c.EisLink, c.SystemName,
                c.Kind.ToString(), c.Status.ToString(),
                c.OwnerId, c.Owner.FullName,
                c.Stages
                    .OrderBy(s => s.OrderNumber)
                    .Select(s => new StageDto(
                        s.Id, s.ContractId, s.OrderNumber,
                        s.Name, s.PlannedDate, s.IsCompleted, s.CreatedAt))
                    .ToList(),
                c.CreatedAt))
            .FirstAsync(ct);

        return contract;
    }
}
