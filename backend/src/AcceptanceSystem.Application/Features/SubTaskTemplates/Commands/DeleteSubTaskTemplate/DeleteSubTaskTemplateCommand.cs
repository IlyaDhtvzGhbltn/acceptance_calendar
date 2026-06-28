using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.SubTaskTemplates.Commands.DeleteSubTaskTemplate;

public sealed record DeleteSubTaskTemplateCommand(Guid Id) : IRequest<Result>;
