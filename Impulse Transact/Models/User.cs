using Impulse_Transact.Enums;

namespace Impulse_Transact.Models;

public class User
{
    public Guid Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string? ImageUrl { get; set; }
    public UserType UserType { get; set; } = UserType.BaseUser;
    public ICollection<Account> Accounts { get; set; } = new List<Account>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<StoredFile> StoredFiles { get; set; } = new List<StoredFile>();
}