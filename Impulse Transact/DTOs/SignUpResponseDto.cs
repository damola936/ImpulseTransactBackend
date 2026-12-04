namespace Impulse_Transact.DTOs;

public sealed record SignUpResponseDto(
    string AccountNumber,
    string Email,
    string? ImageUrl,
    StoredFileResponseDto? Image = null);
