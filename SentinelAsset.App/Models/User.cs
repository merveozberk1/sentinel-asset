namespace SentinelAsset.App.Models;

// Uygulamaya giriş yapan kullanıcı (Users tablosu)
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";   // Şifre düz yazı değil, hash olarak saklanır
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
