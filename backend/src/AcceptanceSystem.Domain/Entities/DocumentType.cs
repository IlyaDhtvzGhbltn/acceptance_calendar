using AcceptanceSystem.Domain.Common;

namespace AcceptanceSystem.Domain.Entities;

// Справочник типов документов комплектности (источник — матрица «Списки документов и ГК»).
// Матрица хранится булевыми флагами в самой сущности: применимость по типу ГК × требование по роли.
public class DocumentType : BaseEntity
{
    public string Name { get; private set; } = null!;
    public int OrderNumber { get; private set; }
    public bool IsActive { get; private set; }

    // Применимость по типу контракта (колонки «Используется»).
    public bool UsedInModernization { get; private set; }
    public bool UsedInMaintenance { get; private set; }
    public bool UsedInMaintenanceAdaptive { get; private set; }

    // Требование документа проверяющей ролью (колонки «Требуется»).
    public bool RequiredForAnalyst { get; private set; }
    public bool RequiredForSre { get; private set; }
    public bool RequiredForReleaseManager { get; private set; }

    private DocumentType() { }

    public static DocumentType Create(
        string name,
        int orderNumber,
        bool isActive,
        bool usedInModernization,
        bool usedInMaintenance,
        bool usedInMaintenanceAdaptive,
        bool requiredForAnalyst,
        bool requiredForSre,
        bool requiredForReleaseManager)
    {
        var documentType = new DocumentType { Id = Guid.NewGuid() };
        documentType.Apply(name, orderNumber, isActive,
            usedInModernization, usedInMaintenance, usedInMaintenanceAdaptive,
            requiredForAnalyst, requiredForSre, requiredForReleaseManager);
        return documentType;
    }

    public void Update(
        string name,
        int orderNumber,
        bool isActive,
        bool usedInModernization,
        bool usedInMaintenance,
        bool usedInMaintenanceAdaptive,
        bool requiredForAnalyst,
        bool requiredForSre,
        bool requiredForReleaseManager)
        => Apply(name, orderNumber, isActive,
            usedInModernization, usedInMaintenance, usedInMaintenanceAdaptive,
            requiredForAnalyst, requiredForSre, requiredForReleaseManager);

    private void Apply(
        string name,
        int orderNumber,
        bool isActive,
        bool usedInModernization,
        bool usedInMaintenance,
        bool usedInMaintenanceAdaptive,
        bool requiredForAnalyst,
        bool requiredForSre,
        bool requiredForReleaseManager)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Document type name is required.");

        Name = name.Trim();
        OrderNumber = orderNumber;
        IsActive = isActive;
        UsedInModernization = usedInModernization;
        UsedInMaintenance = usedInMaintenance;
        UsedInMaintenanceAdaptive = usedInMaintenanceAdaptive;
        RequiredForAnalyst = requiredForAnalyst;
        RequiredForSre = requiredForSre;
        RequiredForReleaseManager = requiredForReleaseManager;
    }
}
