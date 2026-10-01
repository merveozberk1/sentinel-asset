using System;
using System.Collections.Generic;
using System.Linq;
using SentinelAsset.App.Models;
using SentinelAsset.App.Services;

namespace SentinelAsset.App.Data;

// Geliştirme ve sunum için örnek veri. Sadece Personnel ve Equipment tabloları boşsa eklenir.
public static class DemoData
{
    public static void Seed(AppDbContext db)
    {
        if (db.Personnel.Any() || db.Equipment.Any()) return;

        var today = DateTime.Today;

        // ---- Personeller ----
        var people = new (string First, string Last, string Dept)[]
        {
            ("Ahmet",   "Yılmaz", "Bilgi İşlem"),
            ("Elif",    "Demir",  "Güvenlik"),
            ("Mehmet",  "Kaya",   "Teknik Servis"),
            ("Ayşe",    "Çelik",  "Lojistik"),
            ("Mustafa", "Şahin",  "Güvenlik"),
            ("Zeynep",  "Arslan", "Bilgi İşlem"),
            ("Ali",     "Koç",    "Teknik Servis"),
            ("Fatma",   "Aydın",  "Lojistik"),
        };

        var personnel = people.Select((p, i) => new Personnel
        {
            RegistrationNo = $"P-{i + 1:000}",
            FirstName = p.First,
            LastName = p.Last,
            Department = p.Dept,
            IsTurkishCitizen = true,
            IdentityNumber = IdentityValidator.GenerateValidTc(i + 1),
            PhoneCountryCode = "+90",
            Phone = $"53200000{i + 10}",
            Email = $"{p.First}.{p.Last}@kurum.local".ToLower()
                .Replace("ı", "i").Replace("ç", "c").Replace("ş", "s").Replace("ö", "o").Replace("ü", "u").Replace("ğ", "g"),
        }).ToList();
        db.Personnel.AddRange(personnel);

        // ---- Ekipmanlar ----
        var categories = db.EquipmentCategories.ToDictionary(c => c.Name);

        var templates = new (string Name, string Brand, string Model, string Category, Criticality Crit)[]
        {
            ("Laptop",                  "Dell",      "Latitude 5440",       "Bilgisayar",   Criticality.Orta),
            ("Laptop",                  "Lenovo",    "ThinkPad T14",        "Bilgisayar",   Criticality.Orta),
            ("Tablet",                  "Samsung",   "Galaxy Tab Active5",  "Tablet",       Criticality.Orta),
            ("Akıllı Telefon",          "Samsung",   "Galaxy XCover 7",     "Telefon",      Criticality.Dusuk),
            ("El Telsizi",              "Motorola",  "DP4400e",             "Telsiz",       Criticality.Yuksek),
            ("Güvenlik Kamerası",       "Hikvision", "DS-2CD2143",          "Kamera",       Criticality.Orta),
            ("GPS Cihazı",              "Garmin",    "GPSMAP 66s",          "GPS Cihazı",   Criticality.Orta),
            ("Ağ Anahtarı",             "Cisco",     "Catalyst 2960",       "Ağ Cihazı",    Criticality.Yuksek),
            ("Monitör",                 "Dell",      "P2423D",              "Monitör",      Criticality.Dusuk),
            ("Lazer Yazıcı",            "HP",        "LaserJet M404",       "Yazıcı",       Criticality.Dusuk),
            ("Multimetre",              "Fluke",     "87V",                 "Ölçüm Cihazı", Criticality.Orta),
            ("Dayanıklı Laptop",        "Panasonic", "Toughbook FZ-55",     "Bilgisayar",   Criticality.Yuksek),
            ("Kablosuz Erişim Noktası", "Ubiquiti",  "UniFi U6",            "Ağ Cihazı",    Criticality.Orta),
            ("Termal Kamera",           "FLIR",      "E54",                 "Kamera",       Criticality.Yuksek),
        };

        var equipment = new List<Equipment>();
        for (int i = 1; i <= 30; i++)
        {
            var t = templates[(i - 1) % templates.Length];
            equipment.Add(new Equipment
            {
                Code = $"EQ-{i:0000}",
                Name = t.Name,
                Brand = t.Brand,
                Model = t.Model,
                SerialNumber = $"SN{100000 + i * 7919}",
                Criticality = t.Crit,
                Category = categories[t.Category],
                CreatedAt = today.AddDays(-300 + i),
            });
        }

        // Proje senaryosundaki EQ-0027 (Toughbook)
        var eq27 = equipment[26];
        eq27.Name = "Dayanıklı Laptop";
        eq27.Brand = "Panasonic";
        eq27.Model = "Toughbook FZ-55";
        eq27.SerialNumber = "23891839";
        eq27.Criticality = Criticality.Yuksek;
        eq27.Category = categories["Bilgisayar"];

        db.Equipment.AddRange(equipment);

        // ---- Zimmet kayıtları ----
        var assignments = new List<Assignment>();

        // EQ-0001..0012 ve EQ-0027: şu an zimmetli (ReturnDate boş)
        var assignedNow = Enumerable.Range(1, 12).Append(27);
        foreach (int i in assignedNow)
        {
            var eq = equipment[i - 1];
            eq.Status = EquipmentStatus.Zimmetli;

            // EQ-0027'yi en son zimmetlenmiş gösterelim
            DateTime assignedDate = i == 27 ? today.AddDays(-9) : today.AddDays(-i * 5);

            assignments.Add(new Assignment
            {
                Equipment = eq,
                Personnel = personnel[(i - 1) % personnel.Count],
                AssignedDate = assignedDate,
            });

            // İlk 4 ekipmanın ve EQ-0027'nin eski kullanıcısı da olsun (iade edilmiş geçmiş kayıt)
            if (i <= 4 || i == 27)
            {
                assignments.Add(new Assignment
                {
                    Equipment = eq,
                    Personnel = personnel[(i + 3) % personnel.Count],
                    AssignedDate = assignedDate.AddDays(-150),
                    ReturnDate = assignedDate.AddDays(-10),
                    Note = "Depoya iade edildi.",
                });
            }
        }

        // EQ-0018..0020: depoda ama geçmişte kullanılmış
        foreach (int i in new[] { 18, 19, 20 })
        {
            assignments.Add(new Assignment
            {
                Equipment = equipment[i - 1],
                Personnel = personnel[i % personnel.Count],
                AssignedDate = today.AddDays(-90 - i),
                ReturnDate = today.AddDays(-40 - i),
            });
        }
        db.Assignments.AddRange(assignments);

        // ---- Bakım / arıza kayıtları ----
        var records = new List<MaintenanceRecord>();

        // EQ-0013, 0014: bakımda
        equipment[12].Status = EquipmentStatus.Bakimda;
        records.Add(new MaintenanceRecord
        {
            Equipment = equipment[12], Type = MaintenanceType.Bakim,
            Description = "Yıllık periyodik bakım.",
            RecordDate = today.AddDays(-4), Status = MaintenanceStatus.Bakimda,
        });
        equipment[13].Status = EquipmentStatus.Bakimda;
        records.Add(new MaintenanceRecord
        {
            Equipment = equipment[13], Type = MaintenanceType.Bakim,
            Description = "Lens temizliği ve kalibrasyon.",
            RecordDate = today.AddDays(-2), Status = MaintenanceStatus.Bakimda,
        });

        // EQ-0015..0017: arızalı
        string[] faults = { "Ekran açılmıyor.", "Şarj olmuyor.", "Ağ bağlantısı kopuyor." };
        for (int k = 0; k < 3; k++)
        {
            var eq = equipment[14 + k];
            eq.Status = EquipmentStatus.Arizali;
            records.Add(new MaintenanceRecord
            {
                Equipment = eq, Type = MaintenanceType.Ariza,
                Description = faults[k],
                RecordDate = today.AddDays(-1 - k), Status = MaintenanceStatus.Acik,
            });
        }

        // EQ-0027: geçmişte tamamlanmış arıza kaydı
        records.Add(new MaintenanceRecord
        {
            Equipment = eq27, Type = MaintenanceType.Ariza,
            Description = "Batarya şarj olmuyor.",
            RecordDate = today.AddDays(-60), Status = MaintenanceStatus.Tamamlandi,
            CompletedDate = today.AddDays(-50),
        });

        // EQ-0005: geçmişte tamamlanmış bakım kaydı
        records.Add(new MaintenanceRecord
        {
            Equipment = equipment[4], Type = MaintenanceType.Bakim,
            Description = "Anten değişimi.",
            RecordDate = today.AddDays(-45), Status = MaintenanceStatus.Tamamlandi,
            CompletedDate = today.AddDays(-43),
        });
        db.MaintenanceRecords.AddRange(records);
    }
}
