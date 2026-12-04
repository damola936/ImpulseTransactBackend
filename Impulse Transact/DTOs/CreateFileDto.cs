using System.ComponentModel.DataAnnotations;

namespace Impulse_Transact.DTOs;

public sealed record CreateFileDto([Required] IFormFile File);