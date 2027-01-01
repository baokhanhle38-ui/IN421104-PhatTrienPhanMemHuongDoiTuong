using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduHub.Application.CheckIns;
using Microsoft.Extensions.Configuration;

namespace EduHub.Infrastructure.Auth;

/// <summary>
/// Payload QR = base64url(json{eventId, issuedAt}) + "." + base64url(HMAC-SHA256).
/// Sống 15 phút. Ký bằng QrSettings:Secret (nếu không có thì dùng JwtSettings:Secret).
/// </summary>
public class QrTokenService(IConfiguration config, TimeProvider clock) : IQrTokenService
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    private byte[] GetSecretBytes()
    {
        var secret = config["QrSettings:Secret"];
        if (string.IsNullOrEmpty(secret))
            secret = config["JwtSettings:Secret"];
        if (string.IsNullOrEmpty(secret))
            throw new InvalidOperationException("Missing QrSettings:Secret or JwtSettings:Secret.");
        return Encoding.UTF8.GetBytes(secret);
    }

    public QrPayload Generate(Guid eventId)
    {
        var issued = clock.GetUtcNow();
        var data = new QrBody(eventId, issued.ToUnixTimeSeconds());
        var json = JsonSerializer.SerializeToUtf8Bytes(data);
        var body = Base64UrlEncode(json);
        var sig = Base64UrlEncode(Sign(body));
        return new QrPayload($"{body}.{sig}", (issued + Lifetime).UtcDateTime);
    }

    public QrValidation Validate(string payload, out Guid eventId)
    {
        eventId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(payload))
            return QrValidation.Invalid;

        var parts = payload.Split('.');
        if (parts.Length != 2 || string.IsNullOrEmpty(parts[0]) || string.IsNullOrEmpty(parts[1]))
            return QrValidation.Invalid;

        try
        {
            var providedSig = Base64UrlDecode(parts[1]);
            var expectedSig = Sign(parts[0]);
            if (!CryptographicOperations.FixedTimeEquals(providedSig, expectedSig))
                return QrValidation.Invalid;

            var jsonBytes = Base64UrlDecode(parts[0]);
            var data = JsonSerializer.Deserialize<QrBody>(jsonBytes);
            if (data is null || data.eventId == Guid.Empty)
                return QrValidation.Invalid;

            var issuedAt = DateTimeOffset.FromUnixTimeSeconds(data.issuedAt);
            if (clock.GetUtcNow() > issuedAt + Lifetime)
                return QrValidation.Expired;

            eventId = data.eventId;
            return QrValidation.Valid;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return QrValidation.Invalid;
        }
    }

    private byte[] Sign(string body) =>
        HMACSHA256.HashData(GetSecretBytes(), Encoding.UTF8.GetBytes(body));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        var pad = (4 - s.Length % 4) % 4;
        if (pad > 0) s += new string('=', pad);
        return Convert.FromBase64String(s);
    }

    private sealed record QrBody(Guid eventId, long issuedAt);
}
