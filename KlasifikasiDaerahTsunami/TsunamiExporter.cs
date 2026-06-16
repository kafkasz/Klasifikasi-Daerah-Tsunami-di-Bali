using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SkiaSharp;
using MiniExcelLibs;

namespace KlasifikasiDaerahTsunami
{
    public class TsunamiExportRow
    {
        public string Kabupaten { get; set; } = string.Empty;
        public string Kecamatan { get; set; } = string.Empty;
        public double JarakPantaiKm { get; set; }
        public double KetinggianMdpl { get; set; }
        public double KepadatanPenduduk { get; set; }
        public string KondisiEvakuasi { get; set; } = string.Empty;
        public double SkorKerentananANN { get; set; }
        public string StatusRisikoFuzzy { get; set; } = string.Empty;
    }

    public static class TsunamiExporter
    {
        public static void ExportToExcel(string filePath, List<TsunamiArea> areas)
        {
            var rows = new List<TsunamiExportRow>();
            foreach (var area in areas)
            {
                var res = TsunamiClassifierAI.Predict(area.JarakPantai, area.Ketinggian, area.Kepadatan, area.Evakuasi);
                rows.Add(new TsunamiExportRow
                {
                    Kabupaten = area.Kabupaten,
                    Kecamatan = area.Nama,
                    JarakPantaiKm = area.JarakPantai,
                    KetinggianMdpl = area.Ketinggian,
                    KepadatanPenduduk = area.Kepadatan,
                    KondisiEvakuasi = area.Evakuasi,
                    SkorKerentananANN = Math.Round(res.RiskScore, 2),
                    StatusRisikoFuzzy = res.RiskStatus
                });
            }
            MiniExcel.SaveAs(filePath, rows, overwriteFile: true);
        }

        public static void ExportToJpg(string filePath, List<TsunamiArea> areas)
        {
            // Prediksi status risiko untuk seluruh data
            int aman = 0, waspada = 0, siaga = 0, bahaya = 0;
            var predictions = new List<(TsunamiArea Area, PredictionResult Result)>();

            foreach (var area in areas)
            {
                var res = TsunamiClassifierAI.Predict(area.JarakPantai, area.Ketinggian, area.Kepadatan, area.Evakuasi);
                predictions.Add((area, res));

                if (res.RiskStatus == "AMAN") aman++;
                else if (res.RiskStatus == "WASPADA") waspada++;
                else if (res.RiskStatus == "SIAGA") siaga++;
                else if (res.RiskStatus == "BAHAYA") bahaya++;
            }

            int total = areas.Count;

            // Buat bitmap 1920x1080 HD
            using var bitmap = new SKBitmap(1920, 1080);
            using var canvas = new SKCanvas(bitmap);

            // 1. Background
            canvas.Clear(SKColor.Parse("#F8FAFC")); // Slate Light Background

            // Tambahkan gradien tipis di atas canvas
            using (var paint = new SKPaint())
            {
                paint.Shader = SKShader.CreateLinearGradient(
                    new SKPoint(0, 0),
                    new SKPoint(1920, 1080),
                    new[] { SKColor.Parse("#FFFFFF"), SKColor.Parse("#EFF6FF") }, // White to light blue
                    null,
                    SKShaderTileMode.Clamp);
                canvas.DrawRect(0, 0, 1920, 1080, paint);
            }

            // 2. Header
            using var paintTitle = new SKPaint
            {
                Color = SKColor.Parse("#0F172A"),
                TextSize = 44,
                IsAntialias = true,
                Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold)
            };
            canvas.DrawText("LAPORAN HASIL SIMULASI KERENTANAN TSUNAMI BALI", 80, 100, paintTitle);

            using var paintSubtitle = new SKPaint
            {
                Color = SKColor.Parse("#475569"),
                TextSize = 22,
                IsAntialias = true,
                Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Italic)
            };
            canvas.DrawText("Pemodelan Cerdas berbasis Hybrid Artificial Neural Network & Logika Fuzzy", 80, 140, paintSubtitle);

            // Garis pembatas header
            using var paintLine = new SKPaint { Color = SKColor.Parse("#CBD5E1"), StrokeWidth = 3 };
            canvas.DrawLine(80, 175, 1840, 175, paintLine);

            // 3. Card Kiri: Ringkasan Statistik & Grafik
            float cardLeftX = 80;
            float cardLeftY = 220;
            float cardLeftW = 840;
            float cardLeftH = 750;

            // Render Card background
            using var cardPaint = new SKPaint { Color = SKColor.Parse("#FFFFFF"), IsAntialias = true };
            using var borderPaint = new SKPaint { Color = SKColor.Parse("#E2E8F0"), Style = SKPaintStyle.Stroke, StrokeWidth = 2, IsAntialias = true };
            canvas.DrawRoundRect(cardLeftX, cardLeftY, cardLeftW, cardLeftH, 16, 16, cardPaint);
            canvas.DrawRoundRect(cardLeftX, cardLeftY, cardLeftW, cardLeftH, 16, 16, borderPaint);

            using var paintCardTitle = new SKPaint
            {
                Color = SKColor.Parse("#1E3A8A"),
                TextSize = 28,
                IsAntialias = true,
                Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold)
            };
            canvas.DrawText("Ringkasan Statistik Risiko", cardLeftX + 40, cardLeftY + 60, paintCardTitle);

            // Draw total label
            using var paintText = new SKPaint { Color = SKColor.Parse("#334155"), TextSize = 20, IsAntialias = true };
            canvas.DrawText($"Total Kecamatan yang Disimulasikan: {total} Kecamatan", cardLeftX + 40, cardLeftY + 110, paintText);

            // Status Boxes
            float statusY = cardLeftY + 160;
            DrawStatusBadge(canvas, cardLeftX + 40, statusY, "AMAN", aman, "#166534", "#DCFCE7");
            DrawStatusBadge(canvas, cardLeftX + 230, statusY, "WASPADA", waspada, "#B45309", "#FEF3C7");
            DrawStatusBadge(canvas, cardLeftX + 420, statusY, "SIAGA", siaga, "#C2410C", "#FFEDD5");
            DrawStatusBadge(canvas, cardLeftX + 610, statusY, "BAHAYA", bahaya, "#B91C1C", "#FEE2E2");

            // Diagram Batang Horizontal
            float chartY = cardLeftY + 300;
            float chartH = 360;
            canvas.DrawText("Diagram Proporsi Distribusi Risiko", cardLeftX + 40, chartY - 20, paintCardTitle);

            // Gambar Gridlines
            using var gridPaint = new SKPaint { Color = SKColor.Parse("#F1F5F9"), StrokeWidth = 1 };
            for (int i = 1; i <= 4; i++)
            {
                float x = cardLeftX + 220 + (i * 120);
                canvas.DrawLine(x, chartY, x, chartY + chartH, gridPaint);
            }

            int[] counts = { aman, waspada, siaga, bahaya };
            string[] labels = { "AMAN", "WASPADA", "SIAGA", "BAHAYA" };
            string[] colors = { "#166534", "#D97706", "#EA580C", "#DC2626" };

            float barY = chartY + 40;
            float maxCount = counts.Max();
            if (maxCount == 0) maxCount = 1;

            for (int i = 0; i < 4; i++)
            {
                // Label
                using var labelPaint = new SKPaint
                {
                    Color = SKColor.Parse("#475569"),
                    TextSize = 18,
                    IsAntialias = true,
                    Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold)
                };
                canvas.DrawText(labels[i], cardLeftX + 40, barY + 25, labelPaint);

                // Bar Background
                float barMaxW = 500;
                using var barBgPaint = new SKPaint { Color = SKColor.Parse("#F1F5F9"), IsAntialias = true };
                canvas.DrawRoundRect(cardLeftX + 200, barY, barMaxW, 36, 6, 6, barBgPaint);

                // Bar Fill
                float barW = (counts[i] / maxCount) * barMaxW;
                if (barW > 0)
                {
                    using var barFillPaint = new SKPaint { Color = SKColor.Parse(colors[i]), IsAntialias = true };
                    canvas.DrawRoundRect(cardLeftX + 200, barY, barW, 36, 6, 6, barFillPaint);
                }

                // Angka
                canvas.DrawText($"{counts[i]} ({((double)counts[i]/total)*100:F0}%)", cardLeftX + 210 + barW, barY + 25, paintText);

                barY += 75;
            }

            // 4. Card Kanan: Top 5 Daerah Berisiko Tinggi
            float cardRightX = 1000;
            float cardRightY = 220;
            float cardRightW = 840;
            float cardRightH = 750;

            canvas.DrawRoundRect(cardRightX, cardRightY, cardRightW, cardRightH, 16, 16, cardPaint);
            canvas.DrawRoundRect(cardRightX, cardRightY, cardRightW, cardRightH, 16, 16, borderPaint);

            canvas.DrawText("Kecamatan Risiko Kerentanan Tertinggi", cardRightX + 40, cardRightY + 60, paintCardTitle);
            canvas.DrawText("Berdasarkan perhitungan Skor Algoritma Jaringan Saraf Tiruan (ANN)", cardRightX + 40, cardRightY + 95, paintSubtitle);

            // Gambar Tabel Header
            float tableY = cardRightY + 160;
            using var tableHeaderBg = new SKPaint { Color = SKColor.Parse("#0F172A"), IsAntialias = true };
            canvas.DrawRoundRect(cardRightX + 40, tableY, cardRightW - 80, 48, 8, 8, tableHeaderBg);

            using var tableHeaderText = new SKPaint
            {
                Color = SKColor.Parse("#FFFFFF"),
                TextSize = 18,
                IsAntialias = true,
                Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold)
            };
            canvas.DrawText("KECAMATAN (KABUPATEN)", cardRightX + 60, tableY + 31, tableHeaderText);
            canvas.DrawText("SKOR ANN", cardRightX + 460, tableY + 31, tableHeaderText);
            canvas.DrawText("STATUS", cardRightX + 660, tableY + 31, tableHeaderText);

            // Urutkan top 5
            var top5 = predictions.OrderByDescending(p => p.Result.RiskScore).Take(5).ToList();
            float rowY = tableY + 70;

            foreach (var item in top5)
            {
                // Background row alternate
                using var rowBg = new SKPaint { Color = SKColor.Parse("#F8FAFC"), IsAntialias = true };
                canvas.DrawRoundRect(cardRightX + 40, rowY, cardRightW - 80, 70, 8, 8, rowBg);

                // Nama Kecamatan & Kabupaten
                using var cellBold = new SKPaint { Color = SKColor.Parse("#0F172A"), TextSize = 18, IsAntialias = true, Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold) };
                using var cellSub = new SKPaint { Color = SKColor.Parse("#64748B"), TextSize = 14, IsAntialias = true };
                canvas.DrawText(item.Area.Nama.ToUpper(), cardRightX + 60, rowY + 30, cellBold);
                canvas.DrawText(item.Area.Kabupaten, cardRightX + 60, rowY + 52, cellSub);

                // Skor ANN
                using var scorePaint = new SKPaint { Color = SKColor.Parse("#0284C7"), TextSize = 20, IsAntialias = true, Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold) };
                canvas.DrawText($"{item.Result.RiskScore:F2} / 10.0", cardRightX + 460, rowY + 41, scorePaint);

                // Badge Status
                string badgeColorHex = "#E2E8F0";
                string badgeTextHex = "#475569";
                if (item.Result.RiskStatus == "BAHAYA") { badgeColorHex = "#FEE2E2"; badgeTextHex = "#B91C1C"; }
                else if (item.Result.RiskStatus == "SIAGA") { badgeColorHex = "#FFEDD5"; badgeTextHex = "#C2410C"; }
                else if (item.Result.RiskStatus == "WASPADA") { badgeColorHex = "#FEF3C7"; badgeTextHex = "#B45309"; }
                else { badgeColorHex = "#DCFCE7"; badgeTextHex = "#166534"; }

                DrawStatusPill(canvas, cardRightX + 660, rowY + 18, item.Result.RiskStatus, badgeTextHex, badgeColorHex);

                rowY += 90;
            }

            // 5. Footer
            using var paintFooter = new SKPaint
            {
                Color = SKColor.Parse("#64748B"),
                TextSize = 16,
                IsAntialias = true
            };
            string footerText = $"Dokumen Laporan Simulasi Digital Tsunami • Dibuat Otomatis pada {DateTime.Now:dd MMM yyyy HH:mm:ss}";
            canvas.DrawText(footerText, 80, 1025, paintFooter);

            // Simpan ke File JPG
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
            using var stream = File.OpenWrite(filePath);
            data.SaveTo(stream);
        }

        private static void DrawStatusBadge(SKCanvas canvas, float x, float y, string label, int count, string textColorHex, string bgColorHex)
        {
            float width = 150;
            float height = 90;

            using var bgPaint = new SKPaint { Color = SKColor.Parse(bgColorHex), IsAntialias = true };
            using var textPaint = new SKPaint { Color = SKColor.Parse(textColorHex), TextSize = 14, IsAntialias = true, Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold) };
            using var countPaint = new SKPaint { Color = SKColor.Parse(textColorHex), TextSize = 28, IsAntialias = true, Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold) };

            canvas.DrawRoundRect(x, y, width, height, 10, 10, bgPaint);

            // Center Label
            canvas.DrawText(label, x + 15, y + 30, textPaint);
            // Center Count
            canvas.DrawText($"{count}", x + 15, y + 70, countPaint);
        }

        private static void DrawStatusPill(SKCanvas canvas, float x, float y, string text, string textColorHex, string bgColorHex)
        {
            float w = 120;
            float h = 34;

            using var bg = new SKPaint { Color = SKColor.Parse(bgColorHex), IsAntialias = true };
            using var txt = new SKPaint
            {
                Color = SKColor.Parse(textColorHex),
                TextSize = 14,
                IsAntialias = true,
                Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold)
            };

            canvas.DrawRoundRect(x, y, w, h, 6, 6, bg);

            // Center Text
            float textWidth = txt.MeasureText(text);
            float startX = x + ((w - textWidth) / 2);
            canvas.DrawText(text, startX, y + 22, txt);
        }
    }
}
