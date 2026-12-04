using System.ComponentModel.DataAnnotations;

namespace Impulse_Transact.DTOs;

public sealed record UpdateUserRequest(
    [StringLength(250)] string? FirstName,
    [StringLength(250)] string? LastName,
    [StringLength(250)] string? ImageUrl,
    CreateFileDto? Image);