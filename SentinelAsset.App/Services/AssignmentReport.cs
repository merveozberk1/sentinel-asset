using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SentinelAsset.App.Data;
using SentinelAsset.App.Models;

namespace SentinelAsset.App.Services;

// Zimmet Tutanağı: bir personele verilen (ve gerekirse iade edilen) ekipmanların imzalı belgesi.
public static class AssignmentReport
{
    // assignmentIds: tutanağa girecek zimmet kayıtları. Hepsi aynı personele ait olmalı.
    public static void Create(string path, IReadOnlyList<int> assignmentIds)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var ids = assignmentIds.ToList();

        using var db = new AppDbContext();

        // Assignments + Equipment + EquipmentCategories + Personnel + Users tablolarının JOIN'i
        var items = db.Assignments
            .Include(a => a.Equipment).ThenInclude(e => e!.Category)
            .Include(a => a.Personnel)
            .Include(a => a.AssignedBy)
            .Include(a => a.ReturnedBy)
            .Where(a => ids.Contains(a.Id))
            .OrderBy(a => a.Equipment!.Code)
            .ToList();

        if (items.Count == 0)
            throw new InvalidOperationException("Zimmet kaydı bulunamadı.");

        var person = items[0].Personnel!;
        if (items.Any(a => a.PersonnelId != person.Id))
            throw new InvalidOperationException("Bir tutanağa sadece aynı personelin zimmetleri girebilir.");

        string fullName = $"{person.FirstName} {person.LastName}";
        string identityLabel = person.IsTurkishCitizen ? "T.C. Kimlik No" : "Pasaport No";
        string documentNo = $"ZMT-{DateTime.Now:yyyyMMdd}-{person.Id:000}";

        bool anyReturned = items.Any(a => a.ReturnDate != null);

        // Teslim eden / iade alan: işlemi yapan kullanıcı adları (eski kayıtta yoksa çizgi)
        string givenBy = JoinNames(items.Select(a => a.AssignedBy?.FullName));
        string takenBackBy = JoinNames(items.Where(a => a.ReturnDate != null).Select(a => a.ReturnedBy?.FullName));

        var notes = items.Where(a => !string.IsNullOrWhiteSpace(a.Note))
            .Select(a => $"{a.Equipment!.Code}: {a.Note}").ToList();

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#1E293B"));

                // ---------- Üst bilgi ----------
                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("SENTINEL ASSET").FontSize(9).FontColor("#64748B").Bold();
                            left.Item().Text("ZİMMET TUTANAĞI").FontSize(20).Bold();
                        });
                        row.ConstantItem(190).AlignRight().Column(right =>
                        {
                            right.Item().Text($"Tutanak No: {documentNo}").FontSize(9);
                            right.Item().Text($"Düzenlenme tarihi: {DateTime.Now:dd.MM.yyyy}").FontSize(9);
                        });
                    });
                    col.Item().PaddingTop(8).LineHorizontal(1).LineColor("#CBD5E1");
                });

                // ---------- İçerik ----------
                page.Content().PaddingTop(14).Column(col =>
                {
                    col.Spacing(14);

                    // Personel bilgileri
                    col.Item().Column(sec =>
                    {
                        sec.Item().Text("Teslim Alan Personel").FontSize(12).Bold();
                        sec.Item().PaddingTop(6).Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(90); c.RelativeColumn();
                                c.ConstantColumn(100); c.RelativeColumn();
                            });

                            t.Cell().Element(Label).Text("Ad Soyad");
                            t.Cell().Element(Value).Text(fullName);
                            t.Cell().Element(Label).Text(identityLabel);
                            t.Cell().Element(Value).Text(person.IdentityNumber ?? "-");

                            t.Cell().Element(Label).Text("Sicil No");
                            t.Cell().Element(Value).Text(person.RegistrationNo);
                            t.Cell().Element(Label).Text("Birim");
                            t.Cell().Element(Value).Text(person.Department);
                        });
                    });

                    // Ekipman tablosu
                    col.Item().Column(sec =>
                    {
                        sec.Item().Text($"Zimmetlenen Ekipmanlar ({items.Count})").FontSize(12).Bold();
                        sec.Item().PaddingTop(6).Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(22);    // No
                                c.ConstantColumn(54);    // Kod
                                c.RelativeColumn(3);     // Ekipman
                                c.RelativeColumn(2);     // Kategori
                                c.RelativeColumn(2);     // Seri no
                                c.ConstantColumn(72);    // Teslim
                                c.ConstantColumn(72);    // İade
                            });

                            t.Header(h =>
                            {
                                foreach (var title in new[] { "No", "Kod", "Ekipman", "Kategori", "Seri No", "Teslim Tarihi", "İade Tarihi" })
                                    h.Cell().Element(HeaderCell).Text(title).Bold().FontSize(9);
                            });

                            int n = 1;
                            foreach (var a in items)
                            {
                                var e = a.Equipment!;
                                string brandModel = $"{e.Brand} {e.Model}".Trim();

                                t.Cell().Element(BodyCell).Text(n++.ToString());
                                t.Cell().Element(BodyCell).Text(e.Code).Bold();
                                t.Cell().Element(BodyCell).Column(c =>
                                {
                                    c.Item().Text(e.Name);
                                    if (brandModel != "")
                                        c.Item().Text(brandModel).FontSize(8).FontColor("#64748B");
                                });
                                t.Cell().Element(BodyCell).Text(e.Category?.Name ?? "-");
                                t.Cell().Element(BodyCell).Text(e.SerialNumber);
                                t.Cell().Element(BodyCell).Text(a.AssignedDate.ToString("dd.MM.yyyy"));
                                t.Cell().Element(BodyCell).Text(a.ReturnDate?.ToString("dd.MM.yyyy") ?? "-");
                            }
                        });
                    });

                    // Beyan
                    col.Item().Background("#F8FAFC").Border(1).BorderColor("#E2E8F0").Padding(10).Column(c =>
                    {
                        c.Spacing(4);
                        c.Item().Text(
                            "Yukarıda bilgileri yazılı ekipman(lar), belirtilen tarih(ler)de sağlam ve eksiksiz olarak teslim alınmıştır. " +
                            "Zimmetli ekipmanlar kuruma aittir; görev süresince özenle kullanılacak, kayıp, hasar ve arızalar " +
                            "derhal bildirilecek, görev değişikliği veya ayrılışta iade edilecektir.").FontSize(9);

                        if (anyReturned)
                            c.Item().Text("İade tarihi yazılı ekipman(lar) belirtilen tarihte iade edilmiş ve teslim alınmıştır.").FontSize(9);
                    });

                    // Açıklamalar
                    if (notes.Count > 0)
                    {
                        col.Item().Column(sec =>
                        {
                            sec.Item().Text("Açıklamalar").FontSize(12).Bold();
                            foreach (var note in notes)
                                sec.Item().PaddingTop(2).Text(note).FontSize(9);
                        });
                    }

                    // İmzalar
                    col.Item().PaddingTop(10).Row(row =>
                    {
                        row.RelativeItem().Element(c => Signature(c, "TESLİM EDEN", givenBy, "Kurum yetkilisi"));
                        row.ConstantItem(40);
                        row.RelativeItem().Element(c => Signature(c, "TESLİM ALAN", fullName, $"Sicil No: {person.RegistrationNo}"));
                    });

                    if (anyReturned)
                    {
                        col.Item().PaddingTop(6).Row(row =>
                        {
                            row.RelativeItem().Element(c => Signature(c, "İADE ALAN", takenBackBy, "Kurum yetkilisi"));
                            row.ConstantItem(40);
                            row.RelativeItem().Element(c => Signature(c, "İADE EDEN", fullName, $"Sicil No: {person.RegistrationNo}"));
                        });
                    }
                });

                // ---------- Alt bilgi ----------
                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text("Bu belge Sentinel Asset tarafından oluşturulmuştur.").FontSize(8).FontColor("#94A3B8");
                    row.ConstantItem(80).AlignRight().Text(t =>
                    {
                        t.Span("Sayfa ").FontSize(8).FontColor("#94A3B8");
                        t.CurrentPageNumber().FontSize(8).FontColor("#94A3B8");
                    });
                });
            });
        }).GeneratePdf(path);
    }

    private static string JoinNames(IEnumerable<string?> names)
    {
        var distinct = names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n!).Distinct().ToList();
        return distinct.Count == 0 ? "-" : string.Join(", ", distinct);
    }

    private static void Signature(IContainer c, string title, string name, string subtitle)
    {
        c.Column(col =>
        {
            col.Item().Text(title).Bold().FontSize(10);
            col.Item().PaddingTop(2).Text(name);
            col.Item().Text(subtitle).FontSize(8).FontColor("#64748B");
            col.Item().PaddingTop(40).LineHorizontal(1).LineColor("#475569");
            col.Item().PaddingTop(2).Text("Ad Soyad / İmza / Tarih").FontSize(8).FontColor("#94A3B8");
        });
    }

    private static IContainer Label(IContainer c)
        => c.BorderBottom(1).BorderColor("#E2E8F0").PaddingVertical(4).PaddingRight(6)
            .DefaultTextStyle(x => x.FontSize(9).FontColor("#64748B"));

    private static IContainer Value(IContainer c)
        => c.BorderBottom(1).BorderColor("#E2E8F0").PaddingVertical(4).PaddingRight(10);

    private static IContainer HeaderCell(IContainer c)
        => c.Background("#F1F5F9").BorderBottom(1).BorderColor("#CBD5E1").PaddingVertical(5).PaddingHorizontal(5);

    private static IContainer BodyCell(IContainer c)
        => c.BorderBottom(1).BorderColor("#E2E8F0").PaddingVertical(4).PaddingHorizontal(5);
}
