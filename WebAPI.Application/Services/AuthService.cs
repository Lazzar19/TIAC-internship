using WebAPI.Application.Interfaces;
using WebAPI.Domain;

namespace WebAPI.Application;

public sealed class AuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwords;
    private readonly ITokenService _tokens;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly SessionService _sessions;

    public AuthService(
        IUserRepository users,
        IPasswordHasher passwords,
        ITokenService tokens,
        IRefreshTokenRepository refreshTokens,
        SessionService sessions)
    {
        _users = users;
        _passwords = passwords;
        _tokens = tokens;
        _refreshTokens = refreshTokens;
        _sessions = sessions;
    }

    public async Task<AuthResponseDTO?> LoginAsync(LoginDTO dto)
    {
        var user = await _users.GetByEmailAsync(dto.Email);
        if (user is null || !_passwords.Verify(user.PasswordHash, dto.Password))
            return null;

        var refreshTokenValue = _tokens.GenerateRefreshToken();
        await _refreshTokens.AddAsync(RefreshToken.Issue(user.ID, refreshTokenValue, DateTime.UtcNow));

        return new AuthResponseDTO
        {
            Token = _tokens.GenerateToken(user),
            RefreshToken = refreshTokenValue,
            Username = user.Username
        };
    }

    public async Task<AuthResponseDTO?> RefreshAsync(RefreshRequestDTO dto)
    {
        var refreshTokenValue = _tokens.GenerateRefreshToken();
        var rotation = await _refreshTokens.RotateAsync(dto.RefreshToken, refreshTokenValue, DateTime.UtcNow);
        if (!rotation.Succeeded || rotation.User is null)
            return null;

        return new AuthResponseDTO
        {
            Token = _tokens.GenerateToken(rotation.User),
            RefreshToken = refreshTokenValue,
            Username = rotation.User.Username
        };
    }

    public Task LogoutAsync(int userId) => _sessions.RevokeAsync(userId);
}
