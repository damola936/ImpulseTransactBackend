using Impulse_Transact.Enums;

namespace Impulse_Transact.DTOs;

public sealed record UserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    DateTimeOffset CreatedAt,
    string? ImageUrl,
    StoredFileResponseDto? Image,
    UserType UserType,
    ICollection<AccountResponseDto> Accounts);