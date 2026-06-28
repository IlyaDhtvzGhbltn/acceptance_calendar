using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.UpdateSubTaskTemplate;

public sealed record UpdateSubTaskTemplateCommand(
    Guid Id,
    string Title) : IRequest<Result<SubTaskTemplateDto>>;
