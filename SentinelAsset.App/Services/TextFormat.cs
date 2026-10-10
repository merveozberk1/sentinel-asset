using System.Globalization;
using System.Text;

namespace SentinelAsset.App.Services;

// Kullanıcının yazdığı metinleri kayıttan önce düzenler (baş harf büyütme gibi).
// Türkçe kültürü kullanılır: i -> İ, ı -> I.
public static class TextFormat
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Ad, soyad, birim için: her kelimenin ilk harfi büyük, kalanı küçük.
    // "ahmet YILMAZ" -> "Ahmet Yılmaz"
    public static string TitleCase(string text)
        => Transform(text, word => First(word) + word[1..].ToLower(Tr));

    // Ekipman adı, marka, kategori için: sadece TAMAMEN küçük yazılmış kelimelerin ilk harfi büyür.
    // "dayanıklı laptop" -> "Dayanıklı Laptop", ama "HP" ve "iPhone" aynen kalır.
    public static string Capitalize(string text)
        => Transform(text, word => word == word.ToLower(Tr) ? First(word) + word[1..] : word);

    // Kelime kelime dönüştürür. Boşluk ve tire kelime ayırıcıdır ("ali-veli" iki kelime).
    private static string Transform(string text, System.Func<string, string> convert)
    {
        text = text.Trim();
        var result = new StringBuilder();
        var word = new StringBuilder();

        foreach (char c in text)
        {
            if (c == ' ' || c == '-')
            {
                if (word.Length > 0) { result.Append(convert(word.ToString())); word.Clear(); }

                // Art arda gelen boşlukları tek boşluğa indir
                bool repeatedSpace = c == ' ' && result.Length > 0 && result[^1] == ' ';
                if (!repeatedSpace) result.Append(c);
            }
            else
            {
                word.Append(c);
            }
        }
        if (word.Length > 0) result.Append(convert(word.ToString()));

        return result.ToString();
    }

    private static string First(string word) => word[..1].ToUpper(Tr);
}
