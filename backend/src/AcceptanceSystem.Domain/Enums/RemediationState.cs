namespace AcceptanceSystem.Domain.Enums;

// Жизненный цикл устранения мелкого (Minor) замечания при приёмке-с-замечаниями.
// Open → РП ответил (AnsweredByRp) → исполнитель-автор подтвердил (Resolved) →
// МП/Админ принял (Accepted) либо отклонил (обратно в Open для нового круга).
// Закрывает ГК только Accepted. Валиден только при Status == HasComments && Severity == Minor.
public enum RemediationState
{
    Open = 1,
    AnsweredByRp = 2,
    Resolved = 3,
    Accepted = 4
}
