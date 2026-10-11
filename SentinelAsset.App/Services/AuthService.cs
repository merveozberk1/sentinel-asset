using System;
using System.Linq;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.Services;

public static class AuthService
{
    public const int MinPasswordLength = 8;

    // Kullanıcı bulunamadığında da bir şifre doğrulaması yaparız: yanıt süresi aynı kalır,
    // böylece "bu kullanıcı adı var mı?" bilgisi süreden anlaşılamaz.
    private static readonly Lazy<string> DummyHash = new(() => PasswordHasher.Hash("kullanici-yok"));

    // Sistemde en az bir kullanıcı var mı? Yoksa ilk kurulum ekranı gösterilir.
    public static bool HasUsers()
    {
        using var db = new AppDbContext();
        return db.Users.Any();
    }

    // Kullanıcı adı ve şifre doğruysa kullanıcıyı döndürür, değilse null.
    public static User? Authenticate(string username, string password)
    {
        using var db = new AppDbContext();

        // SQL karşılığı: SELECT * FROM "Users" WHERE "Username" = @username AND "IsActive" = true LIMIT 1
        var user = db.Users.FirstOrDefault(u => u.Username == username && u.IsActive);

        if (user == null)
        {
            PasswordHasher.Verify(password, DummyHash.Value);
            return null;
        }

        if (!PasswordHasher.Verify(password, user.PasswordHash)) return null;

        // Eski (zayıf) ayarla hash'lenmiş şifre başarılı girişte güncel ayarla yenilenir.
        if (PasswordHasher.NeedsRehash(user.PasswordHash))
        {
            user.PasswordHash = PasswordHasher.Hash(password);
            db.SaveChanges();
        }

        return user;
    }

    // İlk kurulum: sistemde hiç kullanıcı yokken yönetici hesabını oluşturur. Hata varsa mesajı döndürür.
    public static string? CreateFirstUser(string username, string fullName, string password)
    {
        username = username.Trim();
        fullName = fullName.Trim();

        if (username.Length < 3 || username.Contains(' '))
            return "Kullanıcı adı en az 3 karakter olmalı ve boşluk içermemeli.";
        if (fullName == "")
            return "Ad soyad boş bırakılamaz.";
        if (password.Length < MinPasswordLength)
            return $"Şifre en az {MinPasswordLength} karakter olmalı.";
        if (string.Equals(password, username, StringComparison.OrdinalIgnoreCase))
            return "Şifre kullanıcı adıyla aynı olamaz.";

        using var db = new AppDbContext();

        // Güvenlik: kurulum ekranı yalnızca hiç kullanıcı yokken çalışır.
        if (db.Users.Any())
            return "Sistemde zaten bir kullanıcı var.";

        db.Users.Add(new User
        {
            Username = username,
            FullName = fullName,
            PasswordHash = PasswordHasher.Hash(password),
        });
        db.SaveChanges();

        // Kullanıcı eklenmeden önce oluşmuş (örnek) kayıtları bu ilk kullanıcıya ata
        DbSeeder.AttributeLegacyRecords(db);
        return null;
    }
}
