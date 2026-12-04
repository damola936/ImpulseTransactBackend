using System.ComponentModel.DataAnnotations;

namespace Impulse_Transact.DTOs;

public sealed record CreateUserRequest(
    [EmailAddress] [Required] string Email,
    [Required] string Password,
    [Required] [StringLength(250)] string FirstName,
    [Required] [StringLength(250)] string LastName,
    [Required] CreateAccountRequest CreateAccountRequest,
    [StringLength(250)] string? ImageUrl,
    CreateFileDto? Image);