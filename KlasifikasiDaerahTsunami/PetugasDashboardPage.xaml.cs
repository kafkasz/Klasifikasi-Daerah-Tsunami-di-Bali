using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace KlasifikasiDaerahTsunami
{
    public partial class PetugasDashboardPage : ContentPage
    {
        private List<TsunamiArea> areaDatabase = new List<TsunamiArea>();
        private string currentFilter = "ALL";
        private string currentSearchQuery = string.Empty;
        private List<TsunamiAreaDisplay> displayList = new List<TsunamiAreaDisplay>();

        public PetugasDashboardPage()
        {
            InitializeComponent();
            LabelTanggal.Text = DateTime.Now.ToString("dd MMM yyyy");
            LoadDataFromDatabase();
        }

        private void LoadDataFromDatabase()
        {
            areaDatabase = TsunamiDatabase.GetAllAreas();
            UpdateRiskStatistics();
            RefreshDisplayList();
            _ = LoadMapDataAsync();
        }

        private async Task LoadMapDataAsync()
        {
            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync("map_bali.html");
                using var reader = new StreamReader(stream);
                string htmlTemplate = await reader.ReadToEndAsync();

                var mapDataList = areaDatabase.Select(area =>
                {
                    var res = TsunamiClassifierAI.Predict(area.JarakPantai, area.Ketinggian, area.Kepadatan, area.Evakuasi);
                    return new
                    {
                        Nama = area.Nama,
                        Kabupaten = area.Kabupaten,
                        JarakPantai = area.JarakPantai,
                        Ketinggian = area.Ketinggian,
                        Kepadatan = area.Kepadatan,
                        Evakuasi = area.Evakuasi,
                        RiskScore = res.RiskScore,
                        RiskStatus = res.RiskStatus
                    };
                }).ToList();

                string json = System.Text.Json.JsonSerializer.Serialize(mapDataList);

                // Inject data JSON into Javascript placeholder
                string placeholder = "/*[MARKER_DATA_PLACEHOLDER]*/ [] /*[/MARKER_DATA_PLACEHOLDER]*/";
                string replacement = $"/*[MARKER_DATA_PLACEHOLDER]*/ {json} /*[/MARKER_DATA_PLACEHOLDER]*/";
                string html = htmlTemplate.Replace(placeholder, replacement);

                Dispatcher.Dispatch(() =>
                {
                    MapWebView.Source = new HtmlWebViewSource { Html = html };
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Gagal memuat peta: {ex.Message}");
            }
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
                LabelResultStatus.Text = "TIDAK DITEMUKAN";
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Colors.Gray;
                LabelResultStatus.TextColor = Microsoft.Maui.Graphics.Colors.White;
                LabelResultScore.Text = "-";
                ProgressRisk.Progress = 0;
                LabelMuAman.Text = "Aman: 0.0";
                LabelMuWaspada.Text = "Waspada: 0.0";
                LabelMuSiaga.Text = "Siaga: 0.0";
                LabelMuBahaya.Text = "Bahaya: 0.0";
                LabelDetailParams.Text = "Kecamatan tidak terdaftar di database Bali.";
                return;
            }

            // Predict using ANN-Fuzzy
            var res = TsunamiClassifierAI.Predict(area.JarakPantai, area.Ketinggian, area.Kepadatan, area.Evakuasi);

            // Update Badge status and color
            LabelResultStatus.Text = res.RiskStatus;
            if (res.RiskStatus == "BAHAYA")
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#FEE2E2");
                LabelResultStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#991B1B");
            }
            else if (res.RiskStatus == "SIAGA")
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#FFEDD5");
                LabelResultStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#C2410C");
            }
            else if (res.RiskStatus == "WASPADA")
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#FEF3C7");
                LabelResultStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#92400E");
            }
            else // AMAN
            {
                FrameBadge.BackgroundColor = Microsoft.Maui.Graphics.Color.FromArgb("#DCFCE7");
                LabelResultStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#166534");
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

        private void OnSaveAreaClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EntryKabupaten.Text) ||
                string.IsNullOrWhiteSpace(EntryNamaBaru.Text) ||
                string.IsNullOrWhiteSpace(EntryJarak.Text) ||
                string.IsNullOrWhiteSpace(EntryTinggi.Text) ||
                string.IsNullOrWhiteSpace(EntryKepadatan.Text) ||
                PickerEvakuasi.SelectedIndex == -1)
            {
                DisplayAlert("Gagal", "Semua data wajib diisi.", "OK");
                return;
            }

            if (!double.TryParse(EntryJarak.Text, out double jarak) ||
                !double.TryParse(EntryTinggi.Text, out double tinggi) ||
                !double.TryParse(EntryKepadatan.Text, out double kepadatan))
            {
                DisplayAlert("Gagal", "Format numerik jarak, tinggi, atau kepadatan salah.", "OK");
                return;
            }

            TsunamiArea newArea = new TsunamiArea
            {
                Kabupaten = EntryKabupaten.Text.Trim(),
                Nama = EntryNamaBaru.Text.Trim(),
                JarakPantai = jarak,
                Ketinggian = tinggi,
                Kepadatan = kepadatan,
                Evakuasi = PickerEvakuasi.SelectedItem.ToString()
            };

            TsunamiDatabase.SaveArea(newArea);
            LoadDataFromDatabase();

            DisplayAlert("Berhasil", $"Data kecamatan {newArea.Nama} berhasil disimpan.", "OK");

            // Clear entries
            EntryKabupaten.Text = string.Empty;
            EntryNamaBaru.Text = string.Empty;
            EntryJarak.Text = string.Empty;
            EntryTinggi.Text = string.Empty;
            EntryKepadatan.Text = string.Empty;
            PickerEvakuasi.SelectedIndex = -1;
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
    }
}