namespace AcceptanceSystem.Domain.Enums;

// Критичность замечания, которую исполнитель указывает при его вынесении.
// Critical → круг доработки; Minor → приёмка-с-замечаниями (устранение «вдогон»).
public enum SubTaskSeverity
{
    Critical = 1,
    Minor = 2
}
