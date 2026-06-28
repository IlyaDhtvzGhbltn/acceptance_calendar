using AcceptanceSystem.Application.Common.Interfaces;
using AcceptanceSystem.Application.Common.Models;
using AcceptanceSystem.Application.Features.Attachments.Common;
using AcceptanceSystem.Application.Features.Tasks.Common;
using AcceptanceSystem.Domain.Constants;
using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskStatus = AcceptanceSystem.Domain.Enums.TaskStatus;

namespace AcceptanceSystem.Application.Features.Tasks.Queries.GetValidationThread;

public sealed class GetValidationThreadQueryHandler
    : IRequestHandler<GetValidationThreadQuery, Result<ValidationThreadDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAttachmentAccessResolver _accessResolver;

    public GetValidationThreadQueryHandler(
        IApplicationDbContext context, ICurrentUserService currentUser, IAttachmentAccessResolver accessResolver)
    {
        _context = context;
        _currentUser = currentUser;
        _accessResolver = accessResolver;
    }

    public async Task<Result<ValidationThreadDto>> Handle(
        GetValidationThreadQuery request, CancellationToken cancellationToken)
    {
        var task = await _context.AcceptanceTasks.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TaskId, cancellationToken);

        if (task is null)
            return Result.Failure<ValidationThreadDto>(Error.TaskNotFound);

        // Базовый доступ к данным задачи — единая модель через резолвер (МП/Админ и РП-владелец
        // всегда; исполнитель — если назначен на подзадачу).
        var access = await _accessResolver.CheckReadAccessAsync(
            AttachmentOwnerType.Task, request.TaskId, cancellationToken);
        if (access.IsFailure)
            return Result.Failure<ValidationThreadDto>(access.Error);

        // Исполнителю тред доступен только для круга доработки (ParentTaskId) — там РП отвечает на его
        // замечание; первичная валидация РП↔МП его не касается (фронт тоже даёт «Доработку» лишь для
        // круга). МП/Админ/РП-владельца резолвер пропустил выше.
        if (task.ParentTaskId is null
            && _currentUser.Role is RoleNames.SRE or RoleNames.Analyst or RoleNames.ReleaseManager)
            return Result.Failure<ValidationThreadDto>(Error.TaskAccessDenied);

        // Тред строится из потока событий задачи (тип акта — из Outcome, порядок — по Sequence),
        // а не из угадывания переходов в аудит-логе.
        var events = await _context.Events.AsNoTracking()
            .Where(r => r.TargetType == EventTarget.Task && r.TaskId == task.Id)
            .Include(r => r.Actor)
            .OrderBy(r => r.Sequence)
            .ToListAsync(cancellationToken);

        var map = TaskRoundResolver.Resolve(events);
        var eventById = events.ToDictionary(r => r.Id);

        // Файлы reject/resubmit уже привязаны к своим событиям.
        var attachmentsByEvent = await _context.ProjectAttachmentsByEventsAsync(
            map.RoundByEntryId.Keys.ToList(), cancellationToken);

        var unlinkedByRound = await ResolveUnlinkedAttachmentsAsync(task.Id, map, cancellationToken);

        var rounds = map.Rounds
            .Select(slice => BuildRound(slice, eventById, attachmentsByEvent, unlinkedByRound))
            .ToList();

        var isArchived = task.Status is not (TaskStatus.PendingValidation or TaskStatus.ValidationRejected);

        return Result.Success(new ValidationThreadDto(rounds, isArchived));
    }

    // Файлы первичной подачи (раунд 1) к событию не привязаны — относим к кругу по времени.
    private async Task<IReadOnlyDictionary<int, List<AttachmentDto>>> ResolveUnlinkedAttachmentsAsync(
        Guid taskId, TaskRoundMap map, CancellationToken ct)
    {
        // Только непривязанные файлы РП — это первичная подача. Непривязанные файлы менеджера
        // (загруженные через «Файлы» вне отклонения) к подаче РП не относятся — иначе попали бы
        // под заголовок «Подача РП» чужим автором.
        var rows = await _context.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == AttachmentOwnerType.Task
                     && a.OwnerId == taskId
                     && a.EventId == null
                     && a.UploadedBy.Role == UserRole.RP)
            .OrderBy(a => a.CreatedAt)
            .Select(a => new
            {
                a.CreatedAt,
                Dto = new AttachmentDto(
                    a.Id, a.OwnerType.ToString(), a.OwnerId,
                    a.Kind != null ? a.Kind.ToString() : null, a.Version,
                    a.OriginalName, a.SizeBytes, a.UploadedBy.FullName, a.CreatedAt)
                {
                    DocumentTypeId = a.DocumentTypeId,
                    DocumentTypeName = a.DocumentType != null ? a.DocumentType.Name : null
                }
            })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => TaskRoundResolver.ResolveAttachmentRound(null, r.CreatedAt, map))
            .ToDictionary(g => g.Key, g => g.Select(r => r.Dto).ToList());
    }

    private static ValidationRoundDto BuildRound(
        TaskRoundSlice slice,
        IReadOnlyDictionary<Guid, AcceptanceEvent> eventById,
        IReadOnlyDictionary<Guid, IReadOnlyList<AttachmentDto>> attachmentsByEvent,
        IReadOnlyDictionary<int, List<AttachmentDto>> unlinkedByRound)
    {
        var submissionEvent = eventById[slice.SubmissionEntryId];

        var submissionFiles = new List<AttachmentDto>();
        if (attachmentsByEvent.TryGetValue(slice.SubmissionEntryId, out var linked))
            submissionFiles.AddRange(linked);
        if (unlinkedByRound.TryGetValue(slice.RoundNumber, out var unlinked))
            submissionFiles.AddRange(unlinked);

        var submission = new ValidationRoundEventDto(
            nameof(ValidationEventKind.Submission),
            ActorName(submissionEvent), submissionEvent.ActorRole ?? string.Empty,
            submissionEvent.CreatedAt, submissionEvent.Comment, submissionFiles);

        ValidationRoundEventDto? decision = null;
        if (slice.DecisionEntryId is { } decisionId)
        {
            var decisionEvent = eventById[decisionId];
            var decisionFiles = attachmentsByEvent.TryGetValue(decisionId, out var df)
                ? df
                : Array.Empty<AttachmentDto>();

            decision = new ValidationRoundEventDto(
                slice.DecisionKind!.Value.ToString(),
                ActorName(decisionEvent), decisionEvent.ActorRole ?? string.Empty,
                decisionEvent.CreatedAt, decisionEvent.Comment, decisionFiles);
        }

        return new ValidationRoundDto(slice.RoundNumber, submission, decision);
    }

    // Системные/фоновые вердикты могут не иметь актора; в треде показываются только Verdict-исходы
    // из HTTP-контекста, поэтому fallback срабатывает лишь как страховка.
    private static string ActorName(AcceptanceEvent ev) => ev.Actor?.FullName ?? "Система";
}
