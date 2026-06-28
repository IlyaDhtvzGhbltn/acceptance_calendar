namespace AcceptanceSystem.Web.Models.Tasks;

// Обе даты null = очистить окно-пожелание.
public sealed record UpdateDesiredWindowRequest(DateOnly? DesiredStartDate, DateOnly? DesiredEndDate);
