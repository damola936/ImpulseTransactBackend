using System.ComponentModel.DataAnnotations;

namespace Impulse_Transact.DTOs;

public sealed record UpdateFullyUserRequest(
    [Required] [StringLength(250)] string FirstName,
    [Required] [StringLength(250)] string LastName,
    [StringLength(250)] string? ImageUrl,
    CreateFileDto? Image);