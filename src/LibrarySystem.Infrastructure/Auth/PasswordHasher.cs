using System.Security.Cryptography;
using System.Text;
using LibrarySystem.Domain.Interfaces.Services;

namespace LibrarySystem.Infrastructure.Auth;

/// <summary>
/// Password Hashing من الصفر باستخدام PBKDF2.
///
/// لماذا PBKDF2 وليس MD5 أو SHA256 مباشرة؟
///   - MD5/SHA256 سريعة جداً → سهل brute-force
///   - PBKDF2 تُكرر عملية الـ Hash آلاف المرات → بطيئة عمداً
///
/// لماذا نستخدم Salt؟
///   - بدونه: نفس الـ password = نفس الـ hash → Rainbow Tables Attack
///   - معه: كل مستخدم له hash مختلف حتى لو نفس الـ password
///
/// الخوارزمية:
///   1. نولّد Salt عشوائي (32 byte)
///   2. Hash = PBKDF2(password + salt, iterations=100_000, outputLength=32)
///   3. نخزن Hash و Salt منفصلَيْن في DB
///   4. للتحقق: نعيد نفس الـ PBKDF2 ونقارن بـ Constant-Time لمنع Timing Attack
/// </summary>
public class PasswordHasher : IPasswordHasher
{
    private const int    SaltSize       = 32;        // 256 bits
    private const int    HashSize       = 32;        // 256 bits
    private const int    Iterations     = 100_000;
    private static readonly HashAlgorithmName Alg = HashAlgorithmName.SHA256;

    public (string hash, string salt) Hash(string password)
    {
        // Step 1: Generate cryptographically random salt
        var saltBytes = RandomNumberGenerator.GetBytes(SaltSize);

        // Step 2: PBKDF2 — Password-Based Key Derivation Function 2
        // يأخذ: password + salt + iterations + output length
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            password:   Encoding.UTF8.GetBytes(password),
            salt:       saltBytes,
            iterations: Iterations,
            hashAlgorithm: Alg,
            outputLength: HashSize
        );

        return (
            hash: Convert.ToBase64String(hashBytes),
            salt: Convert.ToBase64String(saltBytes)
        );
    }

    public bool Verify(string password, string storedHash, string storedSalt)
    {
        var saltBytes = Convert.FromBase64String(storedSalt);

        // Recompute hash with same salt
        var computedHash = Rfc2898DeriveBytes.Pbkdf2(
            password:      Encoding.UTF8.GetBytes(password),
            salt:          saltBytes,
            iterations:    Iterations,
            hashAlgorithm: Alg,
            outputLength:  HashSize
        );

        var storedHashBytes = Convert.FromBase64String(storedHash);

        // Constant-Time Comparison — يمنع Timing Attack
        // لا تستخدم == أو SequenceEqual مباشرة لأنها تتوقف عند أول اختلاف
        // CryptographicOperations.FixedTimeEquals تأخذ نفس الوقت دائماً
        return CryptographicOperations.FixedTimeEquals(computedHash, storedHashBytes);
    }
}
