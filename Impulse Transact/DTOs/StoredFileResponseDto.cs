namespace Impulse_Transact.DTOs;

public sealed record StoredFileResponseDto(
    Guid Id,
    string FileName,
    string ContentType,
    DateTimeOffset UploadedAt
);