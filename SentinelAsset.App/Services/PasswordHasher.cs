using System;
using System.Security.Cryptography;

namespace SentinelAsset.App.Services;

// Şifreleri düz yazı olarak saklamamak için hash'ler (PBKDF2, SHA-256).
// Saklanan format:  tekrarSayisi.salt.hash   (salt = her şifre için rastgele tuz)
public static class PasswordHasher
{
    // Güncel öneri (OWASP) PBKDF2-SHA256 için 600.000 tekrardır.
    // Tekrar sayısı hash'in içinde saklandığı için eski (daha az tekrarlı) hash'ler de doğrulanmaya devam eder.
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string storedHash)
    {
        string[] parts = storedHash.Split('.');
        if (parts.Length != 3) return false;

        int iterations = int.Parse(parts[0]);
        byte[] salt = Convert.FromBase64String(parts[1]);
        byte[] expected = Convert.FromBase64String(parts[2]);

        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    // Eski, daha zayıf ayarla üretilmiş hash mi? Başarılı girişte otomatik yenilenir.
    public static bool NeedsRehash(string storedHash)
    {
        string[] parts = storedHash.Split('.');
        return parts.Length == 3 && int.TryParse(parts[0], out int iterations) && iterations < Iterations;
    }
}
