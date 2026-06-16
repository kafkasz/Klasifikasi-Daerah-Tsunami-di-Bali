using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace KlasifikasiDaerahTsunami
{
    public static class TsunamiDatabase
    {
        private static readonly string DbPath = Path.Combine(FileSystem.AppDataDirectory, "tsunami_database.json");
        private static readonly object LockObj = new object();

        static TsunamiDatabase()
        {
            InitializeDatabase();
        }

        private static void InitializeDatabase()
        {
            lock (LockObj)
            {
                try
                {
                    if (!File.Exists(DbPath))
                    {
                        SaveAreasInternal(TsunamiData.BaliAreas);
                    }

                    // Selalu sinkronkan daftar kecamatan ke file Excel di folder ekspor
                    var areas = GetAllAreas();
                    TsunamiStorageHelper.SyncDistrictsToExportFolder(areas);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Gagal menginisialisasi database tsunami: {ex.Message}");
                }
            }
        }

        public static List<TsunamiArea> GetAllAreas()
        {
            lock (LockObj)
            {
                try
                {
                    if (!File.Exists(DbPath))
                        return new List<TsunamiArea>();

                    string json = File.ReadAllText(DbPath);
                    return JsonSerializer.Deserialize<List<TsunamiArea>>(json) ?? new List<TsunamiArea>();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Gagal membaca database tsunami: {ex.Message}");
                    return new List<TsunamiArea>();
                }
            }
        }

        public static void SaveArea(TsunamiArea area)
        {
            if (area == null || string.IsNullOrWhiteSpace(area.Nama)) return;

            lock (LockObj)
            {
                var areas = GetAllAreas();
                int index = areas.FindIndex(a => a.Nama.Equals(area.Nama.Trim(), StringComparison.OrdinalIgnoreCase));
                
                if (index >= 0)
                {
                    areas[index] = area;
                }
                else
                {
                    areas.Add(area);
                }

                SaveAreasInternal(areas);

                // Sinkronisasi otomatis ke berkas Excel di folder ekspor ketika data diubah
                TsunamiStorageHelper.SyncDistrictsToExportFolder(areas);
            }
        }

        private static void SaveAreasInternal(List<TsunamiArea> areas)
        {
            try
            {
                string json = JsonSerializer.Serialize(areas, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(DbPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Gagal menulis database tsunami: {ex.Message}");
            }
        }
    }
}
