using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;

namespace KlasifikasiDaerahTsunami
{
    public partial class MasyarakatDashboardPage : ContentPage
    {
        private List<TsunamiArea> areaDatabase = new List<TsunamiArea>();
        private string currentFilter = "ALL";
        private string currentSearchQuery = string.Empty;
        private List<TsunamiAreaDisplay> displayList = new List<TsunamiAreaDisplay>();

        public MasyarakatDashboardPage()
        {
            InitializeComponent();
            LoadDataFromDatabase();
        }

        private void LoadDataFromDatabase()
        {
            areaDatabase = TsunamiDatabase.GetAllAreas();
            UpdateRiskStatistics();
            RefreshDisplayList();
        }

        private void UpdateRiskStatistics()
        {
            int amanCount = 0;
            int waspadaCount = 0;
            int siagaCount = 0;
            int bahayaCount = 0;

            foreach (var area in areaDatabase)
            {
                var res = TsunamiClassifierAI.Predict(area.JarakPantai, area.Ketinggian, area.Kepadatan, area.Evakuasi);
                if (res.RiskStatus == "AMAN") amanCount++;
                else if (res.RiskStatus == "WASPADA") waspadaCount++;
                else if (res.RiskStatus == "SIAGA") siagaCount++;
                else if (res.RiskStatus == "BAHAYA") bahayaCount++;
            }

            LabelAmanCount.Text = $"{amanCount}";
            LabelWaspadaCount.Text = $"{waspadaCount}";
            LabelSiagaCount.Text = $"{siagaCount}";
            LabelBahayaCount.Text = $"{bahayaCount}";
        }

        private void OnCheckRiskClicked(object sender, EventArgs e)
        {
            string input = EntryDaerah.Text?.Trim();

            if (string.IsNullOrEmpty(input))
            {
                DisplayAlert("Peringatan", "Masukkan nama kecamatan terlebih dahulu.", "OK");
                return;
            }

            var area = areaDatabase.FirstOrDefault(a =>
                a.Nama.Equals(input, StringComparison.OrdinalIgnoreCase));

            if (area == null)
            {
                LabelStatus.Text = "TIDAK DITEMUKAN";
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Colors.Gray;
                LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.White;
                LabelResultScore.Text = "-";
                ProgressRisk.Progress = 0;
                LabelMuAman.Text = "Aman: 0.0";
                LabelMuWaspada.Text = "Waspada: 0.0";
                LabelMuSiaga.Text = "Siaga: 0.0";
                LabelMuBahaya.Text = "Bahaya: 0.0";
                LabelRecommendation.Text = "Coba masukkan nama kecamatan lain.";
                LabelDetailParams.Text = "Kecamatan tidak terdaftar di database Bali.";
                return;
            }

            // Predict using ANN-Fuzzy
            var res = TsunamiClassifierAI.Predict(area.JarakPantai, area.Ketinggian, area.Kepadatan, area.Evakuasi);

            // Update Badge status and color
            LabelStatus.Text = res.RiskStatus;
            if (res.RiskStatus == "BAHAYA")
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#FEE2E2");
                LabelStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#991B1B");
                LabelRecommendation.Text = "Tingkat risiko BAHAYA! Segera petakan jalur evakuasi mandiri, jauhi pantai, prioritaskan keselamatan, dan ikuti arahan darurat.";
            }
            else if (res.RiskStatus == "SIAGA")
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#FFEDD5");
                LabelStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#C2410C");
                LabelRecommendation.Text = "Tingkat risiko SIAGA! Tingkatkan kewaspadaan, kenali rute evakuasi tercepat, dan siapkan tas siaga bencana.";
            }
            else if (res.RiskStatus == "WASPADA")
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#FEF3C7");
                LabelStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#92400E");
                LabelRecommendation.Text = "Tingkat risiko WASPADA! Tetap waspada, pantau informasi resmi BMKG, dan ketahui lokasi tempat evakuasi sementara.";
            }
            else // AMAN
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#DCFCE7");
                LabelStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#166534");
                LabelRecommendation.Text = "Tingkat risiko AMAN. Wilayah relatif aman dari ancaman tsunami langsung, namun tetap pelajari panduan keselamatan umum.";
            }

            // Update ANN Score
            LabelResultScore.Text = $"{res.RiskScore:F1} / 10.0";
            ProgressRisk.Progress = (res.RiskScore - 1.0) / 9.0; // Map [1, 10] to [0, 1] for Progress bar

            // Update Fuzzy Memberships
            LabelMuAman.Text = $"Aman: {res.MuAman:F2}";
            LabelMuWaspada.Text = $"Waspada: {res.MuWaspada:F2}";
            LabelMuSiaga.Text = $"Siaga: {res.MuSiaga:F2}";
            LabelMuBahaya.Text = $"Bahaya: {res.MuBahaya:F2}";

            // Update details
            LabelDetailParams.Text = $"Kecamatan {area.Nama} ({area.Kabupaten}) | Jarak: {area.JarakPantai:F1} km | Elevasi: {area.Ketinggian:F0} mdpl | Kepadatan: {area.Kepadatan:F0} /km2 | Evakuasi: {area.Evakuasi}";
        }

        private async void OnNlpClicked(object sender, EventArgs e)
        {
            string input = EntryNlpQuestion.Text?.Trim();

            if (string.IsNullOrEmpty(input))
            {
                LabelNlpAnswer.Text = "Masukkan pertanyaan terlebih dahulu.";
                return;
            }

            BtnTanya.IsEnabled = false;
            BtnTanya.Text = "MEMPROSES...";
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            LabelNlpAnswer.Text = "Memproses pertanyaan...";

            try
            {
                string? geminiAnswer = await GeminiService.GetAnswerAsync(input, null);

                if (!string.IsNullOrEmpty(geminiAnswer))
                {
                    LabelNlpAnswer.Text = geminiAnswer;
                }
                else
                {
                    LabelNlpAnswer.Text = GetLocalAnswer(input);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"NLP Gemini error: {ex.Message}");
                LabelNlpAnswer.Text = $"⚠️ {ex.Message}\n\n[Asisten Lokal] Beralih ke asisten lokal:\n{GetLocalAnswer(input)}";
            }
            finally
            {
                BtnTanya.IsEnabled = true;
                BtnTanya.Text = "TANYA";
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
            }
        }

        private string GetLocalAnswer(string input)
        {
            string lower = input.ToLower();

            if (lower.Contains("evakuasi"))
                return "[Asisten Lokal] Evakuasi dilakukan dengan menjauh dari pantai dan menuju tempat tinggi. Ikuti jalur evakuasi dan arahan petugas.";
            else if (lower.Contains("tsunami"))
                return "[Asisten Lokal] Tsunami adalah gelombang laut besar akibat gempa bawah laut, longsor, atau aktivitas vulkanik. Segera ke tempat tinggi jika ada peringatan.";
            else if (lower.Contains("bahaya"))
                return "[Asisten Lokal] Status bahaya berarti daerah memiliki risiko tinggi dan membutuhkan kewaspadaan maksimal. Siapkan tas siaga dan ketahui rute evakuasi.";
            else if (lower.Contains("gempa"))
                return "[Asisten Lokal] Jika merasakan gempa kuat di dekat pantai, segera jauhi pantai dan bergerak ke dataran tinggi tanpa menunggu peringatan resmi.";
            else if (lower.Contains("siaga") || lower.Contains("siap"))
                return "[Asisten Lokal] Kesiapsiagaan meliputi: menyiapkan tas darurat, mengetahui jalur evakuasi, menyimpan nomor darurat, dan berlatih evakuasi secara berkala.";
            else
                return "[Asisten Lokal] Pertanyaan belum dikenali secara lokal. Pastikan API Key Gemini sudah dikonfigurasi untuk jawaban yang lebih lengkap. Kata kunci yang tersedia: tsunami, evakuasi, bahaya, gempa, siaga.";
        }

        private void OnLogoutClicked(object sender, EventArgs e)
        {
            Application.Current.MainPage = new MainPage();
        }

        private void RefreshDisplayList()
        {
            displayList.Clear();
            foreach (var area in areaDatabase)
            {
                var res = TsunamiClassifierAI.Predict(area.JarakPantai, area.Ketinggian, area.Kepadatan, area.Evakuasi);
                
                string badgeColor = "#E2E8F0";
                string badgeTextColor = "#475569";
                
                if (res.RiskStatus == "BAHAYA")
                {
                    badgeColor = "#FEE2E2";
                    badgeTextColor = "#991B1B";
                }
                else if (res.RiskStatus == "SIAGA")
                {
                    badgeColor = "#FFEDD5";
                    badgeTextColor = "#C2410C";
                }
                else if (res.RiskStatus == "WASPADA")
                {
                    badgeColor = "#FEF3C7";
                    badgeTextColor = "#92400E";
                }
                else // AMAN
                {
                    badgeColor = "#DCFCE7";
                    badgeTextColor = "#166534";
                }

                displayList.Add(new TsunamiAreaDisplay
                {
                    Kabupaten = area.Kabupaten,
                    Nama = area.Nama,
                    JarakPantai = area.JarakPantai,
                    Ketinggian = area.Ketinggian,
                    Kepadatan = area.Kepadatan,
                    Evakuasi = area.Evakuasi,
                    RiskScore = res.RiskScore,
                    RiskStatus = res.RiskStatus,
                    BadgeColor = badgeColor,
                    BadgeTextColor = badgeTextColor,
                    FormattedDetails = $"Jarak: {area.JarakPantai:F1} km | Elevasi: {area.Ketinggian:F0} m | Kepadatan: {area.Kepadatan:F0} /km2 | Evakuasi: {area.Evakuasi}"
                });
            }

            ApplyFiltering();
        }

        private void ApplyFiltering()
        {
            var filtered = displayList.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(currentSearchQuery))
            {
                filtered = filtered.Where(a => a.Nama.Contains(currentSearchQuery, StringComparison.OrdinalIgnoreCase) ||
                                               a.Kabupaten.Contains(currentSearchQuery, StringComparison.OrdinalIgnoreCase));
            }

            if (currentFilter != "ALL")
            {
                filtered = filtered.Where(a => a.RiskStatus.Equals(currentFilter, StringComparison.OrdinalIgnoreCase));
            }

            ColViewAreas.ItemsSource = filtered.OrderByDescending(a => a.RiskScore).ToList();
        }

        private void OnFilterClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is string filter)
            {
                currentFilter = filter;
                
                BtnFilterAll.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#E2E8F0");
                BtnFilterAll.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#0F172A");
                BtnFilterAman.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#E2E8F0");
                BtnFilterAman.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#166534");
                BtnFilterWaspada.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#E2E8F0");
                BtnFilterWaspada.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#92400E");
                BtnFilterSiaga.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#E2E8F0");
                BtnFilterSiaga.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#C2410C");
                BtnFilterBahaya.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#E2E8F0");
                BtnFilterBahaya.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#991B1B");

                if (filter == "ALL")
                {
                    btn.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#0F172A");
                    btn.TextColor = Microsoft.Maui.Graphics.Colors.White;
                }
                else if (filter == "AMAN")
                {
                    btn.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#166534");
                    btn.TextColor = Microsoft.Maui.Graphics.Colors.White;
                }
                else if (filter == "WASPADA")
                {
                    btn.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#D97706");
                    btn.TextColor = Microsoft.Maui.Graphics.Colors.White;
                }
                else if (filter == "SIAGA")
                {
                    btn.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#EA580C");
                    btn.TextColor = Microsoft.Maui.Graphics.Colors.White;
                }
                else if (filter == "BAHAYA")
                {
                    btn.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#DC2626");
                    btn.TextColor = Microsoft.Maui.Graphics.Colors.White;
                }

                ApplyFiltering();
            }
        }

        private void OnSearchListTextChanged(object sender, TextChangedEventArgs e)
        {
            currentSearchQuery = e.NewTextValue ?? string.Empty;
            ApplyFiltering();
        }

        private async void OnExportExcelClicked(object sender, EventArgs e)
        {
            try
            {
                string folder = FileSystem.AppDataDirectory;
                #if WINDOWS
                folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                #endif

                string filePath = Path.Combine(folder, "LaporanSimulasiTsunami.xlsx");

                TsunamiExporter.ExportToExcel(filePath, areaDatabase);
                await DisplayAlert("Sukses Ekspor", $"Data berhasil diekspor ke Excel:\n{filePath}", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal ekspor Excel: {ex.Message}", "OK");
            }
        }

        private async void OnExportJpgClicked(object sender, EventArgs e)
        {
            try
            {
                string folder = FileSystem.AppDataDirectory;
                #if WINDOWS
                folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                #endif

                string filePath = Path.Combine(folder, "InfografisSimulasiTsunami.jpg");

                TsunamiExporter.ExportToJpg(filePath, areaDatabase);
                await DisplayAlert("Sukses Ekspor", $"Infografis HD berhasil diekspor ke Gambar:\n{filePath}", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal ekspor Gambar: {ex.Message}", "OK");
            }
        }
    }
}