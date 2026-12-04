using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Impulse_Transact.Middleware {

public class PayloadEncryptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly byte[] _key;

    public PayloadEncryptionMiddleware(RequestDelegate next, IConfiguration config)
    {
        _next = next;
        _key = Convert.FromHexString(
            config["PayloadEncryption:KeyHex"]
                ?? throw new InvalidOperationException("PayloadEncryption:KeyHex is missing"));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Pre-encryption on requests to the file upload endpoint
        var path = context.Request.Path.Value ?? "";
        var skipPaths = new[] { "/files", "/openapi", "/scalar" };

        if (skipPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }
        // ── Decrypt incoming request body ───────────────────────────
        if (HasJsonBody(context.Request))
        {
            context.Request.EnableBuffering();
            var raw = await new StreamReader(context.Request.Body).ReadToEndAsync();
            context.Request.Body.Position = 0;

            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("payload", out var payloadProp))
                {
                    var base64 = payloadProp.GetString()!;
                    var decrypted = Decrypt(base64);

                    // Replace the request body with the decrypted JSON
                    var bytes = Encoding.UTF8.GetBytes(decrypted);
                    context.Request.Body = new MemoryStream(bytes);
                    context.Request.ContentLength = bytes.Length;
                }
            }
            catch (JsonException)
            {
                // Not JSON or not an encrypted envelope — pass through
            }
        }

        // ── Capture and encrypt outgoing response body ──────────────
        var originalBody = context.Response.Body;
        using var memStream = new MemoryStream();
        context.Response.Body = memStream;

        await _next(context);

        memStream.Position = 0;
        var responseBody = await new StreamReader(memStream).ReadToEndAsync();

        if (!string.IsNullOrEmpty(responseBody)
            && context.Response.ContentType?.Contains("application/json") == true)
        {
            var encrypted = Encrypt(responseBody);
            var envelope = JsonSerializer.Serialize(new { payload = encrypted });

            context.Response.Body = originalBody;
            context.Response.ContentLength = Encoding.UTF8.GetByteCount(envelope);
            await context.Response.WriteAsync(envelope);
        }
        else
        {
            memStream.Position = 0;
            context.Response.Body = originalBody;
            await memStream.CopyToAsync(originalBody);
        }
    }

    // ── AES-256-GCM helpers ─────────────────────────────────────────

    private string Encrypt(string plaintext)
    {
        var nonce = new byte[12];                     // 96-bit IV
        RandomNumberGenerator.Fill(nonce);

        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[16];                       // 128-bit auth tag

        using var aes = new AesGcm(_key, 16);
        aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);

        // Format: nonce(12) + ciphertext(N) + tag(16)
        var combined = new byte[nonce.Length + ciphertext.Length + tag.Length];
        nonce.CopyTo(combined, 0);
        ciphertext.CopyTo(combined, nonce.Length);
        tag.CopyTo(combined, nonce.Length + ciphertext.Length);

        return Convert.ToBase64String(combined);
    }

    private string Decrypt(string base64)
    {
        var combined = Convert.FromBase64String(base64);

        var nonce = combined[..12];
        var tag = combined[^16..];
        var ciphertext = combined[12..^16];

        var plaintext = new byte[ciphertext.Length];

        using var aes = new AesGcm(_key, 16);
        aes.Decrypt(nonce, ciphertext, tag, plaintext);

        return Encoding.UTF8.GetString(plaintext);
    }

    private static bool HasJsonBody(HttpRequest request) =>
        request.ContentType?.Contains("application/json") == true
        && request.ContentLength > 0;
}
}