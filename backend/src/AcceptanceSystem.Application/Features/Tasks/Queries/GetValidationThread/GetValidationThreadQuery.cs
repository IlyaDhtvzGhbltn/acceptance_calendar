using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Tasks.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetValidationThread;

public sealed record GetValidationThreadQuery(Guid TaskId) : IRequest<Result<ValidationThreadDto>>;
