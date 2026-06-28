namespace AcceptanceSystem.Application.Common.Interfaces;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }

    /// <summary>
    /// «Сегодня» в бизнес-часовом поясе (например, Europe/Moscow).
    /// </summary>
    DateOnly Today { get; }

    /// <summary>
    /// Переводит UTC-момент в календарную дату бизнес-зоны — чтобы сравнивать
    /// моменты (DecidedAt и т.п.) с календарными датами (Deadline) в одной зоне.
    /// </summary>
    DateOnly ToBusinessDate(DateTime utcDateTime);
}
