using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Calendar.Common;
using MediatR;

namespace AcceptanceSystem.Application.Features.Calendar.Queries.GetPsiWindows;

public sealed record GetPsiWindowsQuery(DateOnly From, DateOnly To)
    : IRequest<Result<IReadOnlyList<PsiWindowDto>>>;
