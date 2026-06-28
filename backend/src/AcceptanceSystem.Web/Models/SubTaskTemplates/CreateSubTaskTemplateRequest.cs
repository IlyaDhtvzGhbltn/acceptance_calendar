using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Web.Models.SubTaskTemplates;

public sealed record CreateSubTaskTemplateRequest(SubTaskRole Role, string Title);
