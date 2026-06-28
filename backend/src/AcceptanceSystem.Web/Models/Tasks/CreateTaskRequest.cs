namespace AcceptanceSystem.Web.Models.Tasks;

// Даты опциональны: РП создаёт без дат, МП/Админ может указать сразу.
// DesiredStart/EndDate — необязательное окно-пожелание РП.
// Comment — обязателен при доработке (ParentTaskId задан): «что исправлено» по замечаниям.
public sealed record CreateTaskRequest(
    Guid StageId,
    DateOnly? PlannedStartDate,
    DateOnly? PlannedEndDate,
    Guid? ParentTaskId,
    DateOnly? DesiredStartDate = null,
    DateOnly? DesiredEndDate = null,
    string? Comment = null);
