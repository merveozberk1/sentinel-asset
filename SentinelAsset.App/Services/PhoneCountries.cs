using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SentinelAsset.App.Services;

// Telefon ülke seçeneği: ad, arama kodu, numaranın uyması gereken kural ve kullanıcıya gösterilecek ipucu
public record CountryOption(string Name, string Code, string Pattern, string Hint)
{
    public string Display => $"{Name} ({Code})";
}

public static class PhoneCountries
{
    // Pattern: ülke koduz, başında 0 olmayan ulusal numara. Yaklaşık hane kontrolüdür.
    public static readonly List<CountryOption> All = new()
    {
        new("Türkiye",          "+90",  @"^[2-5]\d{9}$", "10 haneli olmalı, örn: 532 123 45 67"),
        new("Almanya",          "+49",  @"^\d{10,11}$",  "10-11 haneli olmalı"),
        new("ABD / Kanada",     "+1",   @"^[2-9]\d{9}$", "10 haneli olmalı, örn: 212 555 0123"),
        new("Birleşik Krallık", "+44",  @"^\d{10}$",     "10 haneli olmalı"),
        new("Fransa",           "+33",  @"^[1-9]\d{8}$", "9 haneli olmalı"),
        new("İtalya",           "+39",  @"^\d{9,11}$",   "9-11 haneli olmalı"),
        new("İspanya",          "+34",  @"^\d{9}$",      "9 haneli olmalı"),
        new("Hollanda",         "+31",  @"^\d{9}$",      "9 haneli olmalı"),
        new("Yunanistan",       "+30",  @"^\d{10}$",     "10 haneli olmalı"),
        new("Bulgaristan",      "+359", @"^\d{8,9}$",    "8-9 haneli olmalı"),
        new("Rusya",            "+7",   @"^\d{10}$",     "10 haneli olmalı"),
        new("Ukrayna",          "+380", @"^\d{9}$",      "9 haneli olmalı"),
        new("Azerbaycan",       "+994", @"^\d{9}$",      "9 haneli olmalı"),
        new("İran",             "+98",  @"^\d{10}$",     "10 haneli olmalı"),
        new("Irak",             "+964", @"^\d{10}$",     "10 haneli olmalı"),
        new("Suriye",           "+963", @"^\d{8,9}$",    "8-9 haneli olmalı"),
        new("Suudi Arabistan",  "+966", @"^\d{9}$",      "9 haneli olmalı"),
        new("BAE",              "+971", @"^\d{8,9}$",    "8-9 haneli olmalı"),
        new("Hindistan",        "+91",  @"^\d{10}$",     "10 haneli olmalı"),
        new("Pakistan",         "+92",  @"^\d{10}$",     "10 haneli olmalı"),
        new("Çin",              "+86",  @"^\d{11}$",     "11 haneli olmalı"),
        new("Japonya",          "+81",  @"^\d{9,10}$",   "9-10 haneli olmalı"),
    };

    public static CountryOption Turkey => All[0];

    // Kullanıcının yazdığı numarayı temizler: boşluk, tire, parantez gider; baştaki tek 0 (0532...) atılır.
    public static string Normalize(string input)
    {
        string digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.StartsWith('0')) digits = digits[1..];
        return digits;
    }

    public static bool IsValid(CountryOption country, string nationalNumber)
        => Regex.IsMatch(nationalNumber, country.Pattern);

    // Ekranda gösterim: "+90 5321234567"
    public static string Format(string? countryCode, string? phone)
        => string.IsNullOrEmpty(phone) ? "-" : $"{countryCode ?? Turkey.Code} {phone}";
}
