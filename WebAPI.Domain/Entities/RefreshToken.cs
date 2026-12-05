namespace WebAPI.Domain;

public class RefreshToken
{
    public int Id { get; set; }
    public string Token { get; set; } = string.Empty;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime SessionStartedAt { get; set; } = DateTime.UtcNow;
    public string? ReplacedByTokenHash { get; set; }

    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(1);
    public static readonly TimeSpan AbsoluteSessionLifetime = TimeSpan.FromDays(7);

    public bool IsRevoked => RevokedAt != null;
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsValid => !IsRevoked && !IsExpired;

    public static RefreshToken Issue(int userId, string token, DateTime utcNow)
        => new()
        {
            Token = token,
            UserId = userId,
            ExpiresAt = utcNow.Add(Lifetime),
            CreatedAt = utcNow,
            SessionStartedAt = utcNow
        };

    public RefreshToken Successor(string token, DateTime utcNow)
        => new()
        {
            Token = token,
            UserId = UserId,
            ExpiresAt = utcNow.Add(Lifetime),
            SessionStartedAt = SessionStartedAt,
            CreatedAt = utcNow
        };

    public void Revoke(DateTime utcNow) => RevokedAt = utcNow;

    public bool AcceptsRotation(DateTime utcNow)
        => ExpiresAt > utcNow && utcNow - SessionStartedAt < AbsoluteSessionLifetime;
}
