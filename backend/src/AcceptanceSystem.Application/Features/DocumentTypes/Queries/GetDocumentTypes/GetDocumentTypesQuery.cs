using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.DocumentTypes.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.DocumentTypes.Queries.GetDocumentTypes;

public sealed record GetDocumentTypesQuery : IRequest<Result<IReadOnlyList<DocumentTypeDto>>>;
