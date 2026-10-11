using SentinelAsset.App.Services;

namespace SentinelAsset.Tests;

// Veritabanı gerektirmeyen saf doğrulama ve metin düzenleme testleri
public class ValidatorTests
{
    [Fact]
    public void Uretilen_TC_kimlik_numaralari_gecerlidir()
    {
        for (int seed = 1; seed <= 50; seed++)
            Assert.True(IdentityValidator.IsValidTc(IdentityValidator.GenerateValidTc(seed)), $"seed {seed}");
    }

    [Theory]
    [InlineData("12345678901")]   // Algoritmaya uymuyor
    [InlineData("01234567890")]   // 0 ile başlıyor
    [InlineData("1234567890")]    // 10 hane
    [InlineData("123456789012")]  // 12 hane
    [InlineData("1234567890a")]   // Rakam olmayan karakter
    [InlineData("")]
    public void Gecersiz_TC_kimlik_numaralari_reddedilir(string tc)
        => Assert.False(IdentityValidator.IsValidTc(tc));

    [Theory]
    [InlineData("U1234567", true)]
    [InlineData("ab123456", true)]
    [InlineData("AB1", false)]            // Çok kısa
    [InlineData("ABCDEFGHIJ", false)]     // Çok uzun
    [InlineData("AB-12345", false)]       // Özel karakter
    public void Pasaport_numarasi_dogrulanir(string passport, bool expected)
        => Assert.Equal(expected, IdentityValidator.IsValidPassport(passport));

    [Theory]
    [InlineData("0532 123 45 67", "5321234567")]
    [InlineData("(532) 123-45-67", "5321234567")]
    [InlineData("532 123 45 67", "5321234567")]
    public void Telefon_numarasi_temizlenir(string input, string expected)
        => Assert.Equal(expected, PhoneCountries.Normalize(input));

    [Theory]
    [InlineData("5321234567", true)]
    [InlineData("12345", false)]
    [InlineData("1321234567", false)]     // Türkiye için 1 ile başlayamaz
    [InlineData("53212345678", false)]    // Çok uzun
    public void Turkiye_telefonu_dogrulanir(string number, bool expected)
        => Assert.Equal(expected, PhoneCountries.IsValid(PhoneCountries.Turkey, number));

    [Fact]
    public void Almanya_telefonu_10_11_hane_kabul_eder()
    {
        var de = PhoneCountries.All.First(c => c.Code == "+49");
        Assert.True(PhoneCountries.IsValid(de, "15123456789"));
        Assert.False(PhoneCountries.IsValid(de, "12345"));
    }

    [Theory]
    [InlineData("ahmet YILMAZ", "Ahmet Yılmaz")]
    [InlineData("ilker", "İlker")]
    [InlineData("ışık", "Işık")]
    [InlineData("ayşe-nur çelik", "Ayşe-Nur Çelik")]
    [InlineData("  mehmet   ali ", "Mehmet Ali")]
    [InlineData("bilgi işlem", "Bilgi İşlem")]
    public void Isim_ve_birim_bas_harfleri_buyutulur(string input, string expected)
        => Assert.Equal(expected, TextFormat.TitleCase(input));

    [Theory]
    [InlineData("dayanıklı laptop", "Dayanıklı Laptop")]
    [InlineData("HP", "HP")]               // Markalar bozulmaz
    [InlineData("iPhone 15", "iPhone 15")]
    [InlineData("ağ anahtarı", "Ağ Anahtarı")]
    public void Ekipman_adinda_sadece_kucuk_kelimeler_buyutulur(string input, string expected)
        => Assert.Equal(expected, TextFormat.Capitalize(input));

    [Fact]
    public void Sifre_hash_dogrulanir_ve_her_seferinde_farklidir()
    {
        string h1 = PasswordHasher.Hash("ornek-metin-123");
        string h2 = PasswordHasher.Hash("ornek-metin-123");

        Assert.NotEqual(h1, h2);                                   // Rastgele tuz
        Assert.DoesNotContain("ornek-metin-123", h1);                     // Düz yazı saklanmaz
        Assert.True(PasswordHasher.Verify("ornek-metin-123", h1));
        Assert.False(PasswordHasher.Verify("yanlis", h1));
    }

    [Fact]
    public void QR_kod_png_uretir()
    {
        byte[] png = QrService.CreatePng("EQ-0027");
        Assert.True(png.Length > 100);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png.Take(4).ToArray());   // PNG imzası
    }
}
