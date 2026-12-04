using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Microsoft.AspNetCore.Http.HttpResults;
using Impulse_Transact.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

public static class FileEndpoints
{
    public static void MapFileEndpoints(this WebApplication app)
    {
        const string baseRoute = "/api/files";
        var group = app.MapGroup(baseRoute).WithTags("Files").RequireAuthorization();
        
        #region GET FILE
        group.MapGet("/{id:guid}", async Task<IResult> (
            Guid id, ImpulseTransactContext dbContext, CancellationToken cancellationToken) =>
        {
            var file = await dbContext.Files
                .AsNoTracking()
                .FirstOrDefaultAsync(storedFile => storedFile.Id == id, cancellationToken);

            return file is null
                ? TypedResults.NotFound()
                : TypedResults.File(file.Content, file.ContentType);
        }).WithName("GetFile").WithSummary("Download a stored file");
        #endregion

        #region UPLOAD FILE
        group.MapPost("/", async Task<Results<Created<StoredFileResponseDto>, BadRequest<string>, UnauthorizedHttpResult>> (
            [FromForm] CreateFileDto request, ClaimsPrincipal principal,
            IFileService fileService, CancellationToken cancellationToken) =>
        {
            var userIdValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? principal.FindFirstValue("sub");
            if (!Guid.TryParse(userIdValue, out var userId))
            {
                return TypedResults.Unauthorized();
            }

            var uploadedFile = await fileService.UploadFileAsync(request, userId, cancellationToken);
            return uploadedFile is null
                ? TypedResults.BadRequest("File is empty, exceeds 5 MB, or the user was not found.")
                : TypedResults.Created($"/api/files/{uploadedFile.Id}", uploadedFile);
        }).DisableAntiforgery().WithName("UploadFile").WithSummary("Upload a file");
        #endregion
    }
}