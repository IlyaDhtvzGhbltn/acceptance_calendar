using AcceptanceSystem.Application.Common.Models;
using MediatR;

namespace AcceptanceSystem.Application.Features.Notifications.Commands.SendReminders;

public sealed record SendRemindersCommand : IRequest<Result<SendRemindersResult>>;

public sealed record SendRemindersResult(int T3Count, int T1Count);
