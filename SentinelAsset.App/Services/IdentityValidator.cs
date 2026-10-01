using System.Linq;
using System.Text.RegularExpressions;

namespace SentinelAsset.App.Services;

public static class IdentityValidator
{
    // T.C. kimlik numarası kuralları:
    //  - 11 haneli, ilk hane 0 olamaz
    //  - 10. hane = ((1,3,5,7,9. hanelerin toplamı * 7) - (2,4,6,8. hanelerin toplamı)) mod 10
    //  - 11. hane = ilk 10 hanenin toplamının mod 10'u
    public static bool IsValidTc(string tc)
    {
        if (tc.Length != 11 || !tc.All(char.IsDigit) || tc[0] == '0') return false;

        int[] d = tc.Select(c => c - '0').ToArray();

        int odd = d[0] + d[2] + d[4] + d[6] + d[8];
        int even = d[1] + d[3] + d[5] + d[7];

        int tenth = (((odd * 7) - even) % 10 + 10) % 10;   // C#'ta negatif mod çıkabilir, +10 ile düzeltiyoruz
        int eleventh = d.Take(10).Sum() % 10;

        return d[9] == tenth && d[10] == eleventh;
    }

    // Pasaport numarası: 6-9 karakter, sadece harf ve rakam
    public static bool IsValidPassport(string passport)
        => Regex.IsMatch(passport, @"^[A-Za-z0-9]{6,9}$");

    // Örnek veri için geçerli bir T.C. kimlik numarası üretir.
    public static string GenerateValidTc(int seed)
    {
        long first9 = 100_000_000 + (seed * 7_919_317L) % 800_000_000;
        int[] d = new int[11];
        string s = first9.ToString();
        for (int i = 0; i < 9; i++) d[i] = s[i] - '0';

        int odd = d[0] + d[2] + d[4] + d[6] + d[8];
        int even = d[1] + d[3] + d[5] + d[7];
        d[9] = (((odd * 7) - even) % 10 + 10) % 10;
        d[10] = d.Take(10).Sum() % 10;

        return string.Concat(d);
    }
}
