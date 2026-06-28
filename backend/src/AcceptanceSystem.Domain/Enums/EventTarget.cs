namespace AcceptanceSystem.Domain.Enums;

// Тип цели события — задача, подзадача, этап или ГК (полиморфная привязка, как Attachment.OwnerType).
// Stage/Contract несут только Lifecycle-события (закрытие); их статус — прямое поле, не проекция.
public enum EventTarget
{
    Task = 1,
    SubTask = 2,
    Stage = 3,
    Contract = 4
}
