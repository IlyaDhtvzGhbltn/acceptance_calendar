namespace AcceptanceSystem.Domain.Enums;

// Природа события. Verdict/Systemic/Lifecycle — статус-меняющие события Task/SubTask
// (проекция статуса через EventReducer); Activity — не-статусные действия (создание/
// переназначение/удаление подзадачи, правка дат) и переходы Stage/Contract. Тред — только Verdict.
public enum EventKind
{
    Verdict = 1,
    Systemic = 2,
    Lifecycle = 3,
    Activity = 4
}
