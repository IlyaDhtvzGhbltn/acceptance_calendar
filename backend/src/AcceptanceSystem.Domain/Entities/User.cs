using AcceptanceSystem.Domain.Common;
using AcceptanceSystem.Domain.Enums;

namespace AcceptanceSystem.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; }
    // Главный по роли: ровно один лид на каждую исполнительскую роль (БД-инвариант — частичный
    // уникальный индекс). Лид — исполнитель по умолчанию при автосоздании подзадач.
    public bool IsLead { get; private set; }

    public ICollection<RefreshToken> RefreshTokens { get; private set; } = new List<RefreshToken>();

    // Лидом может быть только исполнительская роль.
    public static bool IsLeadEligible(UserRole role) =>
        role is UserRole.SRE or UserRole.Analyst or UserRole.ReleaseManager;

    private User() { }

    public static User Create(string fullName, string email, UserRole role, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Full name is required.");

        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash is required.");

        return new User
        {
            Id = Guid.NewGuid(),
            FullName = fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            Role = role,
            IsActive = true
        };
    }

    public void UpdateProfile(string fullName, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Full name is required.");

        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");

        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash is required.");

        PasswordHash = passwordHash;
    }

    public void Deactivate()
    {
        if (!IsActive)
            throw new DomainException("User is already deactivated.");

        IsActive = false;
    }

    public void Activate()
    {
        if (IsActive)
            throw new DomainException("User is already active.");

        IsActive = true;
    }

    public void SetRole(UserRole role)
    {
        // Статус лида привязан к роли: любая смена роли (и переход на не-исполнительскую)
        // сбрасывает признак — нового лида назначают явно.
        if (Role != role || !IsLeadEligible(role))
            IsLead = false;

        Role = role;
    }

    public void PromoteToLead()
    {
        if (!IsLeadEligible(Role))
            throw new DomainException("Only SRE, Analyst, or ReleaseManager users can be a lead.");

        IsLead = true;
    }

    public void DemoteFromLead()
    {
        IsLead = false;
    }
}
