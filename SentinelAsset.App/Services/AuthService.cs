using System.Linq;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.Services;

public static class AuthService
{
    // Kullanıcı adı ve şifre doğruysa kullanıcıyı döndürür, değilse null.
    public static User? Authenticate(string username, string password)
    {
        using var db = new AppDbContext();

        // SQL karşılığı: SELECT * FROM "Users" WHERE "Username" = @username AND "IsActive" = true LIMIT 1
        var user = db.Users.FirstOrDefault(u => u.Username == username && u.IsActive);

        if (user == null) return null;
        return PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
    }
}
