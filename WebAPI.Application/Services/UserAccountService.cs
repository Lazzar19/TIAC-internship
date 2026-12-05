using WebAPI.Application.Interfaces;
using WebAPI.Domain;

namespace WebAPI.Application;

public enum UpdateUserResult
{
    Updated,
    NotFound,
    EmailTaken
}

public enum ChangePasswordResult
{
    Changed,
    NotFound,
    WrongPassword
}

public enum DeleteUserResult
{
    Deleted,
    NotFound
}

public enum RegisterUserResult
{
    Created,
    EmailTaken
}

public sealed record RegisterUserOutcome(RegisterUserResult Status, UserDTO? User)
{
    public static RegisterUserOutcome Created(UserDTO user) => new(RegisterUserResult.Created, user);

    public static RegisterUserOutcome EmailTaken() => new(RegisterUserResult.EmailTaken, null);
}

public sealed class UserAccountService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwords;
    private readonly IProductCache _cache;
    private readonly SessionService _sessions;

    public UserAccountService(
        IUserRepository users,
        IPasswordHasher passwords,
        IProductCache cache,
        SessionService sessions)
    {
        _users = users;
        _passwords = passwords;
        _cache = cache;
        _sessions = sessions;
    }

    public async Task<PageResult<UserDTO>> GetPageAsync(int pageNumber, int pageSize)
    {
        var users = await _users.GetAllAsync(pageNumber, pageSize);
        return new PageResult<UserDTO>
        {
            Items = users.Items.Select(user => user.ToDTO()),
            PageNumber = users.PageNumber,
            PageSize = users.PageSize,
            TotalCount = users.TotalCount
        };
    }

    public async Task<UserDTO?> GetByIdAsync(int id)
    {
        var user = await _users.GetByIDAsync(id);
        return user?.ToDTO();
    }

    public async Task<RegisterUserOutcome> RegisterAsync(CreateUserDTO dto)
    {
        if (await _users.EmailExistsAsync(dto.Email))
            return RegisterUserOutcome.EmailTaken();

        var user = User.Create(dto.Username, dto.Email, _passwords.Hash(dto.Password));
        try
        {
            await _users.AddAsync(user);
        }
        catch (EmailAlreadyExistsException)
        {
            return RegisterUserOutcome.EmailTaken();
        }

        return RegisterUserOutcome.Created(user.ToDTO());
    }

    public async Task<UpdateUserResult> UpdateAsync(int id, UpdateUserDTO dto)
    {
        var user = await _users.GetByIDAsync(id);
        if (user is null)
            return UpdateUserResult.NotFound;

        if (!string.Equals(user.Email, dto.Email, StringComparison.OrdinalIgnoreCase) &&
            await _users.EmailExistsAsync(dto.Email))
        {
            return UpdateUserResult.EmailTaken;
        }

        user.ChangeProfile(dto.UserName, dto.Email);
        try
        {
            await _users.UpdateAsync(user);
        }
        catch (EmailAlreadyExistsException)
        {
            return UpdateUserResult.EmailTaken;
        }

        return UpdateUserResult.Updated;
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(int id, ChangePasswordDTO dto)
    {
        var user = await _users.GetByIDAsync(id);
        if (user is null)
            return ChangePasswordResult.NotFound;

        if (!_passwords.Verify(user.PasswordHash, dto.CurrentPassword))
            return ChangePasswordResult.WrongPassword;

        user.ChangePassword(_passwords.Hash(dto.NewPassword));
        await _users.UpdateAsync(user);
        await _sessions.RevokeAsync(id);
        return ChangePasswordResult.Changed;
    }

    public async Task<DeleteUserResult> DeleteAsync(int id)
    {
        var user = await _users.GetByIDAsync(id);
        if (user is null)
            return DeleteUserResult.NotFound;

        var productIds = await _users.DeleteAsync(user);
        foreach (var productId in productIds)
            await _cache.InvalidateAsync(productId);

        return DeleteUserResult.Deleted;
    }
}
