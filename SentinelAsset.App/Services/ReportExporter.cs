using System;
using System.Linq;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SentinelAsset.App.ViewModels;

namespace SentinelAsset.App.Services;

// Raporları Excel (.xlsx) veya PDF dosyasına yazar.
public static class ReportExporter
{
    // ---------------- EXCEL ----------------
    // Tüm raporlar TEK sayfada, alt alta yazılır (PDF'teki gibi).
    public static void ExportExcel(string path, ReportsViewModel data)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Raporlar");

        // Sütun genişlikleri: A: etiket, B: sayı/durum, C: tür, D: tarih, E: açıklama
        sheet.Column(1).Width = 40;
        sheet.Column(2).Width = 22;
        sheet.Column(3).Width = 14;
        sheet.Column(4).Width = 14;
        sheet.Column(5).Width = 42;

        sheet.Cell(1, 1).Value = "Sentinel Asset – Raporlar";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 16;
        sheet.Cell(2, 1).Value = $"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}";
        sheet.Cell(2, 1).Style.Font.FontColor = XLColor.Gray;

        int row = 4;

        // İki sütunlu raporlar
        foreach (var section in data.Sections)
        {
            sheet.Cell(row, 1).Value = section.Title;
            sheet.Cell(row, 1).Style.Font.Bold = true;
            sheet.Cell(row, 1).Style.Font.FontSize = 13;
            row++;

            sheet.Cell(row, 1).Value = section.Description;
            sheet.Cell(row, 1).Style.Font.FontColor = XLColor.Gray;
            row++;

            sheet.Cell(row, 1).Value = section.LabelHeader;
            sheet.Cell(row, 2).Value = section.ValueHeader;
            StyleHeader(sheet.Range(row, 1, row, 2));
            sheet.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            row++;

            foreach (var item in section.Rows)
            {
                sheet.Cell(row, 1).Value = item.Label;
                sheet.Cell(row, 2).Value = item.Value;
                sheet.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                row++;
            }

            if (section.IsEmpty)
            {
                sheet.Cell(row, 1).Value = "Kayıt yok.";
                sheet.Cell(row, 1).Style.Font.FontColor = XLColor.Gray;
                row++;
            }

            row++;   // Raporlar arasında boş satır
        }

        // Bakım / arıza raporu
        sheet.Cell(row, 1).Value = $"Bakımda ve arızalı ekipmanlar ({data.FaultRows.Count})";
        sheet.Cell(row, 1).Style.Font.Bold = true;
        sheet.Cell(row, 1).Style.Font.FontSize = 13;
        row++;

        if (data.HasNoFault)
        {
            sheet.Cell(row, 1).Value = "Açık bakım veya arıza kaydı yok.";
            sheet.Cell(row, 1).Style.Font.FontColor = XLColor.Gray;
        }
        else
        {
            string[] headers = { "Ekipman", "Durum", "Tür", "Tarih", "Açıklama" };
            for (int c = 0; c < headers.Length; c++) sheet.Cell(row, c + 1).Value = headers[c];
            StyleHeader(sheet.Range(row, 1, row, headers.Length));
            row++;

            foreach (var f in data.FaultRows)
            {
                sheet.Cell(row, 1).Value = $"{f.Code} · {f.Name}";
                sheet.Cell(row, 2).Value = f.EquipmentStatus;
                sheet.Cell(row, 3).Value = f.RecordType;
                sheet.Cell(row, 4).Value = f.DateText;
                sheet.Cell(row, 5).Value = f.Description;
                row++;
            }
        }

        workbook.SaveAs(path);
    }

    private static void StyleHeader(IXLRange range)
    {
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
        range.Style.Font.FontColor = XLColor.White;
    }

    // ---------------- PDF ----------------
    public static void ExportPdf(string path, ReportsViewModel data)
    {
        // QuestPDF öğrenci/ders projeleri için ücretsiz Community lisansıyla kullanılır.
        QuestPDF.Settings.License = LicenseType.Community;

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#1E293B"));

                page.Header().Column(col =>
                {
                    col.Item().Text("Sentinel Asset – Raporlar").FontSize(18).Bold();
                    col.Item().Text($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9).FontColor("#64748B");
                    col.Item().PaddingTop(8).LineHorizontal(1).LineColor("#CBD5E1");
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    // İki sütunlu raporlar
                    foreach (var section in data.Sections)
                    {
                        // ShowEntire: başlık, açıklama ve tablo aynı sayfada kalsın (bölünmesin)
                        col.Item().ShowEntire().Column(block =>
                        {
                        block.Item().PaddingTop(14).Text(section.Title).FontSize(12).Bold();
                        block.Item().Text(section.Description).FontSize(9).FontColor("#64748B");

                        block.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.ConstantColumn(90);
                            });

                            table.Header(h =>
                            {
                                h.Cell().Element(HeaderCell).Text(section.LabelHeader).Bold();
                                h.Cell().Element(HeaderCell).AlignRight().Text(section.ValueHeader).Bold();
                            });

                            foreach (var item in section.Rows)
                            {
                                table.Cell().Element(BodyCell).Text(item.Label);
                                table.Cell().Element(BodyCell).AlignRight().Text(item.Value.ToString());
                            }
                        });

                        if (section.IsEmpty)
                            block.Item().PaddingTop(4).Text("Kayıt yok.").FontColor("#94A3B8");
                        });
                    }

                    // Bakım / arıza tablosu
                    // Başlık ile tablo aynı blokta: başlık tek başına sayfa sonunda kalmaz
                    col.Item().Column(block =>
                    {
                    block.Item().PaddingTop(18).Text($"Bakımda ve arızalı ekipmanlar ({data.FaultRows.Count})").FontSize(12).Bold();

                    if (data.HasNoFault)
                    {
                        block.Item().PaddingTop(4).Text("Açık bakım veya arıza kaydı yok.").FontColor("#94A3B8");
                    }
                    else
                    {
                        block.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(52);
                                c.RelativeColumn(2);
                                c.ConstantColumn(52);
                                c.ConstantColumn(38);
                                c.RelativeColumn(3);
                                c.ConstantColumn(58);
                            });

                            table.Header(h =>
                            {
                                foreach (var title in new[] { "Kod", "Ekipman", "Durum", "Tür", "Açıklama", "Tarih" })
                                    h.Cell().Element(HeaderCell).Text(title).Bold();
                            });

                            foreach (var f in data.FaultRows)
                            {
                                table.Cell().Element(BodyCell).Text(f.Code);
                                table.Cell().Element(BodyCell).Text(f.Name);
                                table.Cell().Element(BodyCell).Text(f.EquipmentStatus);
                                table.Cell().Element(BodyCell).Text(f.RecordType);
                                table.Cell().Element(BodyCell).Text(f.Description);
                                table.Cell().Element(BodyCell).Text(f.DateText);
                            }
                        });
                    }
                    });
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Sayfa ").FontSize(9).FontColor("#64748B");
                    t.CurrentPageNumber().FontSize(9).FontColor("#64748B");
                });
            });
        }).GeneratePdf(path);
    }

    private static IContainer HeaderCell(IContainer c)
        => c.Background("#F1F5F9").BorderBottom(1).BorderColor("#CBD5E1").PaddingVertical(5).PaddingHorizontal(6);

    private static IContainer BodyCell(IContainer c)
        => c.BorderBottom(1).BorderColor("#E2E8F0").PaddingVertical(4).PaddingHorizontal(6);
}
