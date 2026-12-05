namespace WebAPI.Domain;

public class User
{
    public int ID { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash {get; set;}  = string.Empty;
    public string Email {get; set;} =  string.Empty;
    public DateTime CreatedAt {get; set;} = DateTime.UtcNow;
    public Role Role { get; set; } = Role.User;
    public ICollection<UserProduct> UserProducts {get; set;} = new List<UserProduct>();

    public static User Create(string username, string email, string passwordHash, Role role = Role.User)
        => new()
        {
            Username = username,
            Email = email,
            PasswordHash = passwordHash,
            Role = role
        };

    public void ChangeProfile(string username, string email)
    {
        Username = username;
        Email = email;
    }

    public void ChangePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
    }
}