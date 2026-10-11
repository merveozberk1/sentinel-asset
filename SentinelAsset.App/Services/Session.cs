using SentinelAsset.App.Models;

namespace SentinelAsset.App.Services;

// Şu an giriş yapmış kullanıcı. Zimmet, iade ve bakım kayıtlarına "işlemi yapan" olarak yazılır.
public static class Session
{
    public static User? CurrentUser { get; set; }

    public static int? CurrentUserId => CurrentUser?.Id;
}
