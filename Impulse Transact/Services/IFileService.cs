using Impulse_Transact.DTOs;

namespace Impulse_Transact.Services;

public interface IFileService
{
    Task<StoredFileResponseDto?> UploadFileAsync(
        CreateFileDto request,
        Guid userId,
        CancellationToken cancellationToken);
}