using Impulse_Transact.Models;

namespace Impulse_Transact.Models;

public sealed class StoredFile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public byte[] Content { get; set; } = [];
    public DateTimeOffset UploadedAt { get; set; }
}