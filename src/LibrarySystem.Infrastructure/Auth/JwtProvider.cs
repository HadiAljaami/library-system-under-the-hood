using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LibrarySystem.Domain.Interfaces.Services;
using LibrarySystem.Shared.Helpers;

namespace LibrarySystem.Infrastructure.Auth;

/// <summary>
/// JWT من الصفر — بدون System.IdentityModel.Tokens.Jwt أو أي مكتبة.
///
/// بنية JWT:
///   Header.Payload.Signature
///   كل جزء مُرمَّز بـ Base64Url (ليس Base64 العادي)
///
/// Header:
///   { "alg": "HS256", "typ": "JWT" }
///
/// Payload (Claims):
///   { "sub": "1", "email": "a@b.com", "role": "User", "iat": 1234, "exp": 1234 }
///
/// Signature:
///   HMACSHA256(
///     base64url(header) + "." + base64url(payload),
///     secretKey
///   )
///
/// للتحقق: نُعيد حساب الـ Signature ونقارنه بالموجود في الـ Token
/// </summary>
public class JwtProvider : IJwtProvider
{
    private readonly string _secretKey;
    private readonly int    _expiryMinutes;

    public JwtProvider(string secretKey, int expiryMinutes = 60)
    {
        if (secretKey.Length < 32)
            throw new ArgumentException("JWT Secret Key must be at least 32 characters");

        _secretKey     = secretKey;
        _expiryMinutes = expiryMinutes;
    }

    // ────────────────────────────────────────────
    // Generate Access Token
    // ────────────────────────────────────────────
    public string GenerateAccessToken(int userId, string email, string role)
    {
        var now = DateTime.UtcNow;

        // 1. Header
        var header = new Dictionary<string, string>
        {
            ["alg"] = "HS256",
            ["typ"] = "JWT"
        };

        // 2. Payload (Claims)
        var payload = new Dictionary<string, object>
        {
            ["sub"]   = userId.ToString(),
            ["email"] = email,
            ["role"]  = role,
            ["iat"]   = DateHelper.ToUnixTimestamp(now),
            ["exp"]   = DateHelper.ToUnixTimestamp(now.AddMinutes(_expiryMinutes))
        };

        // 3. Encode Header & Payload
        var headerEncoded  = Base64UrlEncode(JsonSerializer.Serialize(header));
        var payloadEncoded = Base64UrlEncode(JsonSerializer.Serialize(payload));
        var signingInput   = $"{headerEncoded}.{payloadEncoded}";

        // 4. Sign with HMAC-SHA256
        var signature = ComputeHmacSha256(signingInput, _secretKey);

        return $"{signingInput}.{signature}";
    }

    // ────────────────────────────────────────────
    // Generate Refresh Token (random opaque token)
    // ────────────────────────────────────────────
    public string GenerateRefreshToken()
    {
        // Refresh Token ليس JWT — مجرد random bytes آمنة
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes)
               .Replace('+', '-')
               .Replace('/', '_')
               .TrimEnd('=');
    }

    // ────────────────────────────────────────────
    // Validate Access Token
    // ────────────────────────────────────────────
    public (bool isValid, int userId, string role) ValidateAccessToken(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3)
                return (false, 0, "");

            var headerEncoded  = parts[0];
            var payloadEncoded = parts[1];
            var signature      = parts[2];

            // 1. Verify Signature — recompute and compare
            var signingInput       = $"{headerEncoded}.{payloadEncoded}";
            var expectedSignature  = ComputeHmacSha256(signingInput, _secretKey);

            // Constant-time compare to prevent timing attacks
            if (!ConstantTimeEquals(signature, expectedSignature))
                return (false, 0, "");

            // 2. Decode Payload
            var payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(payloadEncoded));
            var claims      = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(payloadJson)!;

            // 3. Check Expiry
            var exp     = claims["exp"].GetInt64();
            var expDate = DateHelper.FromUnixTimestamp(exp);
            if (DateTime.UtcNow > expDate.ToUniversalTime())
                return (false, 0, "");

            // 4. Extract Claims
            var userId = int.Parse(claims["sub"].GetString()!);
            var role   = claims["role"].GetString()!;

            return (true, userId, role);
        }
        catch
        {
            return (false, 0, "");
        }
    }

    // ────────────────────────────────────────────
    // Helpers
    // ────────────────────────────────────────────

    /// <summary>
    /// Base64Url يختلف عن Base64 العادي في:
    ///   + → -
    ///   / → _
    ///   = (padding) يُحذف
    /// لأن + و / و = لها معنى خاص في الـ URL
    /// </summary>
    private static string Base64UrlEncode(string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        return Convert.ToBase64String(bytes)
               .Replace('+', '-')
               .Replace('/', '_')
               .TrimEnd('=');
    }

    private static byte[] Base64UrlDecode(string input)
    {
        // Restore standard Base64
        var padded = input
            .Replace('-', '+')
            .Replace('_', '/');

        // Add padding back
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "=";  break;
        }

        return Convert.FromBase64String(padded);
    }

    /// <summary>
    /// HMAC-SHA256: Hash-based Message Authentication Code
    /// يضمن أن الـ Token لم يُعدَّل، لأن فقط من يملك الـ SecretKey يستطيع توليد نفس الـ Signature
    /// </summary>
    private static string ComputeHmacSha256(string data, string key)
    {
        var keyBytes  = Encoding.UTF8.GetBytes(key);
        var dataBytes = Encoding.UTF8.GetBytes(data);

        using var hmac = new HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(dataBytes);

        return Convert.ToBase64String(hash)
               .Replace('+', '-')
               .Replace('/', '_')
               .TrimEnd('=');
    }

    private static bool ConstantTimeEquals(string a, string b)
    {
        if (a.Length != b.Length) return false;
        var aBytes = Encoding.UTF8.GetBytes(a);
        var bBytes = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }
}
