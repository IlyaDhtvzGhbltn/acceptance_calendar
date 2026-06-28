using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Domain.Entities;

public class SubTaskTemplate : BaseEntity
{
    public SubTaskRole Role { get; private set; }
    public string Title { get; private set; } = null!;
    public Guid CreatedById { get; private set; }
    // Дефолтные шаблоны задают набор автосоздаваемых подзадач первого круга:
    // текст редактируется МП/Админом, но удалять их нельзя.
    public bool IsDefault { get; private set; }

    public User CreatedBy { get; private set; } = null!;

    private SubTaskTemplate() { }

    public static SubTaskTemplate Create(SubTaskRole role, string title, Guid createdById)
        => Create(role, title, createdById, isDefault: false);

    public static SubTaskTemplate CreateDefault(SubTaskRole role, string title, Guid createdById)
        => Create(role, title, createdById, isDefault: true);

    private static SubTaskTemplate Create(SubTaskRole role, string title, Guid createdById, bool isDefault)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Template title is required.");

        if (createdById == Guid.Empty)
            throw new DomainException("Creator is required.");

        return new SubTaskTemplate
        {
            Id = Guid.NewGuid(),
            Role = role,
            Title = title.Trim(),
            CreatedById = createdById,
            IsDefault = isDefault
        };
    }

    public void Update(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Template title is required.");

        Title = title.Trim();
    }
}
