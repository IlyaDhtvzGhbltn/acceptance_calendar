using AcceptanceSystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Common;

internal static class SubTaskTemplateQueryExtensions
{
    internal static async Task<SubTaskTemplateDto> ProjectSubTaskTemplateDtoAsync(
        this IApplicationDbContext context, Guid templateId, CancellationToken ct) =>
        await context.SubTaskTemplates.AsNoTracking()
            .Where(t => t.Id == templateId)
            .Select(t => new SubTaskTemplateDto(
                t.Id, t.Role.ToString(), t.Title, t.IsDefault, t.CreatedBy.FullName, t.CreatedAt))
            .FirstAsync(ct);
}
