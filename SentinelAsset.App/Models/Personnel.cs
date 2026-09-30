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
    public string? Phone { get; set; }                 // ? = boş olabilir
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;

    // Bu personelin tüm zimmet kayıtları (1 personel -> N zimmet)
    public List<Assignment> Assignments { get; set; } = new();
}
