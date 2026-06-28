using AcceptanceSystem.Domain.Common;

namespace AcceptanceSystem.Domain.Entities;

public class RefreshToken : BaseEntity
{
    public string Token { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsActive => !IsRevoked && !IsExpired;

    public User User { get; private set; } = null!;

    private RefreshToken() { }

    public static RefreshToken Create(string token, Guid userId, DateTime expiresAt)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new DomainException("Token is required.");

        if (userId == Guid.Empty)
            throw new DomainException("User is required.");

        if (expiresAt <= DateTime.UtcNow)
            throw new DomainException("Expiration date must be in the future.");

        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = token,
            UserId = userId,
            ExpiresAt = expiresAt
        };
    }

    public void Revoke()
    {
        if (IsRevoked)
            throw new DomainException("Token is already revoked.");

        RevokedAt = DateTime.UtcNow;
    }
}
