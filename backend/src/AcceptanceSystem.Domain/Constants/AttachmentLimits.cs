namespace AcceptanceSystem.Domain.Constants;

public static class AttachmentLimits
{
    // Единый источник лимита размера вложения: валидация (Application) и лимиты тела (Web/Kestrel).
    // Иначе файл в разрешённом диапазоне отбивается транспортом сырым 413 до валидатора.
    public const long MaxFileSizeBytes = 52_428_800; // 50 MB
}
