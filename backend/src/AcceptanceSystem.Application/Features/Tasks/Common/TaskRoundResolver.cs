using AcceptanceSystem.Domain.Entities;
using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Application.Features.Tasks.Common;

// Тип акта круга согласования.
internal enum ValidationEventKind
{
    Submission, // подача на согласование (создание задачи/круга или resubmit)
    Rejection,  // отклонение МП
    Approval    // согласование МП
}

// Один круг согласования: подача РП и (если есть) решение МП. Идентификаторы — AcceptanceEvent.Id.
internal sealed record TaskRoundSlice(
    int RoundNumber,
    Guid SubmissionEntryId,
    DateTime SubmissionCreatedAt,
    Guid? DecisionEntryId,
    ValidationEventKind? DecisionKind);

internal sealed record TaskRoundMap(
    IReadOnlyList<TaskRoundSlice> Rounds,
    IReadOnlyDictionary<Guid, int> RoundByEntryId);

// Восстанавливает круги согласования РП↔МП из потока событий задачи: тип акта — из Outcome
// (а не угадывается из перехода статусов), порядок — по Sequence. Единый источник нумерации
// итераций: используется и тредом «Валидация», и версионностью во вкладке «Файлы».
internal static class TaskRoundResolver
{
    internal static TaskRoundMap Resolve(IReadOnlyList<AcceptanceEvent> taskEvents)
    {
        var rounds = new List<TaskRoundSlice>();
        var roundByEntry = new Dictionary<Guid, int>();
        TaskRoundSlice? current = null;
        var roundNumber = 0;

        foreach (var ev in taskEvents.OrderBy(r => r.Sequence))
        {
            var kind = Classify(ev);
            if (kind is null)
                continue;

            if (kind == ValidationEventKind.Submission)
            {
                if (current is not null)
                    rounds.Add(current);

                roundNumber++;
                current = new TaskRoundSlice(roundNumber, ev.Id, ev.CreatedAt, null, null);
                roundByEntry[ev.Id] = roundNumber;
            }
            else if (current is { DecisionEntryId: null })
            {
                // Первое решение (reject/approve) закрывает текущий открытый круг.
                current = current with { DecisionEntryId = ev.Id, DecisionKind = kind };
                roundByEntry[ev.Id] = current.RoundNumber;
            }
        }

        if (current is not null)
            rounds.Add(current);

        return new TaskRoundMap(rounds, roundByEntry);
    }

    // Номер круга, к которому относится файл: по привязке к событию (reject/resubmit), иначе —
    // по времени загрузки (первичные файлы подачи раунда 1 к событию не привязаны).
    internal static int ResolveAttachmentRound(Guid? eventId, DateTime createdAt, TaskRoundMap map)
    {
        if (eventId is { } id && map.RoundByEntryId.TryGetValue(id, out var linked))
            return linked;

        var round = 1;
        foreach (var slice in map.Rounds)
            if (slice.SubmissionCreatedAt <= createdAt)
                round = slice.RoundNumber;

        return round;
    }

    private static ValidationEventKind? Classify(AcceptanceEvent ev) => ev.Outcome switch
    {
        EventOutcome.TaskSubmitted => ValidationEventKind.Submission,
        EventOutcome.TaskRejected => ValidationEventKind.Rejection,
        EventOutcome.TaskApproved => ValidationEventKind.Approval,
        _ => null
    };
}
