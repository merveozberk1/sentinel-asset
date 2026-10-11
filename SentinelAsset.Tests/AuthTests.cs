using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;
using SentinelAsset.App.ViewModels;

namespace SentinelAsset.Tests;

// Giriş güvenliği: hash, otomatik yenileme, deneme sınırı, ilk kurulum
public class AuthTests : DatabaseTestBase
{
    [Fact]
    public void Dogru_sifreyle_giris_yapilir_yanlis_sifreyle_yapilamaz()
    {
        Assert.NotNull(AuthService.Authenticate("test", TestDatabase.TestUserPassword));
        Assert.Null(AuthService.Authenticate("test", "yanlis-sifre"));
        Assert.Null(AuthService.Authenticate("olmayan-kullanici", TestDatabase.TestUserPassword));
    }

    [Fact]
    public void Eski_zayif_hash_giriste_otomatik_guncellenir()
    {
        // 100.000 tekrarlı (eski) bir hash üretip kullanıcıya yaz
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2("eski-sifre-123", salt, 100_000, HashAlgorithmName.SHA256, 32);
        string oldHash = $"100000.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";

        using (var db = new AppDbContext())
        {
            db.Users.First(u => u.Username == "test").PasswordHash = oldHash;
            db.SaveChanges();
        }
        Assert.True(PasswordHasher.NeedsRehash(oldHash));

        // Eski hash hâlâ çalışır ve giriş sonrası güncellenir
        Assert.NotNull(AuthService.Authenticate("test", "eski-sifre-123"));

        using var after = new AppDbContext();
        string newHash = after.Users.First(u => u.Username == "test").PasswordHash;
        Assert.False(PasswordHasher.NeedsRehash(newHash));
        Assert.StartsWith("600000.", newHash);
        Assert.True(PasswordHasher.Verify("eski-sifre-123", newHash));
    }

    [Fact]
    public void Bes_hatali_denemeden_sonra_dogru_sifre_bile_kilitlidir()
    {
        User? logged = null;
        var vm = new LoginViewModel(u => logged = u) { Username = "test" };

        for (int i = 0; i < 5; i++)
        {
            vm.Password = "yanlis";
            vm.LoginCommand.Execute(null);
        }
        Assert.Contains("Çok fazla", vm.ErrorMessage);

        vm.Password = TestDatabase.TestUserPassword;   // Doğru şifre
        vm.LoginCommand.Execute(null);
        Assert.Null(logged);                            // Kilit sürerken giriş yapılamaz
        Assert.Contains("saniye", vm.ErrorMessage);
    }

    [Fact]
    public void Hatali_deneme_sayisi_basarili_giristen_sonra_sifirlanir()
    {
        User? logged = null;
        var vm = new LoginViewModel(u => logged = u) { Username = "test" };

        for (int i = 0; i < 4; i++) { vm.Password = "yanlis"; vm.LoginCommand.Execute(null); }
        vm.Password = TestDatabase.TestUserPassword;
        vm.LoginCommand.Execute(null);

        Assert.NotNull(logged);
    }

    [Fact]
    public void Ilk_kurulum_sadece_kullanici_yokken_calisir_ve_sifre_kurallarini_denetler()
    {
        // Kullanıcı varken kurulum reddedilir
        Assert.NotNull(AuthService.CreateFirstUser("baska", "Baska Kisi", "guclu-sifre-1"));

        // Kullanıcıları sil (bağlı kayıtların referansını önce temizle)
        using (var db = new AppDbContext())
        {
            db.Assignments.ExecuteUpdate(s => s.SetProperty(a => a.AssignedByUserId, (int?)null).SetProperty(a => a.ReturnedByUserId, (int?)null));
            db.MaintenanceRecords.ExecuteUpdate(s => s.SetProperty(m => m.CreatedByUserId, (int?)null).SetProperty(m => m.CompletedByUserId, (int?)null));
            db.Users.ExecuteDelete();
        }
        Assert.False(AuthService.HasUsers());

        Assert.NotNull(AuthService.CreateFirstUser("ab", "Yönetici", "guclu-sifre-1"));       // Kullanıcı adı kısa
        Assert.NotNull(AuthService.CreateFirstUser("yonetici", "Yönetici", "kisa"));           // Şifre kısa
        Assert.NotNull(AuthService.CreateFirstUser("yonetici", "Yönetici", "yonetici"));       // Şifre = kullanıcı adı
        Assert.NotNull(AuthService.CreateFirstUser("yonetici", " ", "guclu-sifre-1"));         // Ad soyad boş

        Assert.Null(AuthService.CreateFirstUser("yonetici", "Yönetici", "guclu-sifre-1"));     // Geçerli
        Assert.True(AuthService.HasUsers());
        Assert.NotNull(AuthService.Authenticate("yonetici", "guclu-sifre-1"));

        // Eski kayıtlar ilk kullanıcıya atanmış olmalı
        using var check = new AppDbContext();
        Assert.Equal(0, check.Assignments.Count(a => a.AssignedByUserId == null));
    }

    [Fact]
    public void Kod_icinde_varsayilan_admin_hesabi_olusturulmaz()
    {
        using var db = new AppDbContext();
        Assert.False(db.Users.Any(u => u.Username == "admin"));   // Sadece testin kendi kullanıcısı var
    }
}
