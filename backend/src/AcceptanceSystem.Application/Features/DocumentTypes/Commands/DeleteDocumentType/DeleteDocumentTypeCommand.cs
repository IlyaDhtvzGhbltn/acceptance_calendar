using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Commands.DeleteDocumentType;

public sealed record DeleteDocumentTypeCommand(Guid Id) : IRequest<Result>;
