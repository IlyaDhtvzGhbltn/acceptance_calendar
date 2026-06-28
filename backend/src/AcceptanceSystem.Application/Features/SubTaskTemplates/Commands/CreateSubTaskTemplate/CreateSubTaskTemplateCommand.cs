using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.SubTaskTemplates.Common;
using AcceptanceSystem.Domain.Enums;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.CreateSubTaskTemplate;

public sealed record CreateSubTaskTemplateCommand(
    SubTaskRole Role,
    string Title) : IRequest<Result<SubTaskTemplateDto>>;
