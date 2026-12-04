using Microsoft.AspNetCore.Http.HttpResults;
using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Impulse_Transact.Models;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Services;

public class FileService : IFileService
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private readonly ImpulseTransactContext _dbContext;
    
    public FileService(ImpulseTransactContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StoredFileResponseDto?> UploadFileAsync(
        CreateFileDto request,
        Guid userId,
        CancellationToken cancellationToken)
    {
            var file = request.File;
            if (file is null || file.Length == 0 || file.Length > MaxFileSizeBytes)
            {
                return null;
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(existingUser => existingUser.Id == userId, cancellationToken);
            if (user is null)
            {
                return null;
            }

            await using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, cancellationToken);

            var storedFile = new StoredFile
            {
                Id = Guid.NewGuid(),
                FileName = Path.GetFileName(file.FileName),
                ContentType = file.ContentType,
                Content = buffer.ToArray(),
                UploadedAt = DateTimeOffset.UtcNow,
                UserId = userId,
                User = user
            };

            _dbContext.Files.Add(storedFile);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var responseDto = new StoredFileResponseDto(
                Id: storedFile.Id,
                FileName: storedFile.FileName,
                ContentType: storedFile.ContentType,
                UploadedAt: storedFile.UploadedAt
            );

            return responseDto;
    }
}