using System.ComponentModel.DataAnnotations;

namespace Impulse_Transact.DTOs;

public sealed record LoginRequestDto(
    [EmailAddress] [Required] string Email,
    [Required] string Password
);