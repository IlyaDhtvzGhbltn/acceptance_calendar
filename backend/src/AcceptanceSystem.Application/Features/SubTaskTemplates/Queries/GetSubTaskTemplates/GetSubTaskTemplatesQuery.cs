using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Queries.GetSubTaskTemplates;

public sealed record GetSubTaskTemplatesQuery(SubTaskRole? Role = null)
    : IRequest<Result<IReadOnlyList<SubTaskTemplateDto>>>;
