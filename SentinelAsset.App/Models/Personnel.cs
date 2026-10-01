using System.Collections.Generic;

namespace SentinelAsset.App.Models;

// Ekipman zimmetlenen kurum personeli (Personnel tablosu)
public class Personnel
{
    public int Id { get; set; }
    public string RegistrationNo { get; set; } = "";   // Sicil numarası
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Department { get; set; } = "";

    public bool IsTurkishCitizen { get; set; } = true; // true: IdentityNumber T.C. kimlik no, false: pasaport no
    public string? IdentityNumber { get; set; }

    public string? PhoneCountryCode { get; set; }      // Örn: +90
    public string? Phone { get; set; }                 // Ülke kodsuz numara (532...). ? = boş olabilir
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;

    // Bu personelin tüm zimmet kayıtları (1 personel -> N zimmet)
    public List<Assignment> Assignments { get; set; } = new();
}
