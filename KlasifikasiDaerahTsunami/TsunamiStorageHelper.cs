using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Maui.Storage;
using MiniExcelLibs;

namespace KlasifikasiDaerahTsunami
{
    public class UserExportRow
    {
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string FotoWajah { get; set; } = string.Empty;
        public string WaktuDaftar { get; set; } = string.Empty;
    }

    public static class TsunamiStorageHelper
    {
        public static string GetExportFolder()
        {
            string baseFolder = FileSystem.AppDataDirectory;
            #if WINDOWS
            baseFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            #endif
            string targetFolder = Path.Combine(baseFolder, "DataSimulasiTsunami");
            if (!Directory.Exists(targetFolder))
            {
                Directory.CreateDirectory(targetFolder);
            }
            return targetFolder;
        }

        // Method to automatically export/update user accounts Excel and copy their face photos
        public static void SyncUsersToExportFolder(List<UserRecord> users)
        {
            try
            {
                string folder = GetExportFolder();
                var exportRows = new List<UserExportRow>();

                foreach (var user in users)
                {
                    string filename = string.Empty;
                    if (!string.IsNullOrEmpty(user.FaceImagePath) && File.Exists(user.FaceImagePath))
                    {
                        filename = Path.GetFileName(user.FaceImagePath);
                        string destPath = Path.Combine(folder, filename);
                        
                        // Copy photo to export folder if it is not already there
                        if (user.FaceImagePath != destPath)
                        {
                            try
                            {
                                File.Copy(user.FaceImagePath, destPath, overwrite: true);
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Gagal menyalin foto wajah {user.Username}: {ex.Message}");
                            }
                        }
                    }

                    exportRows.Add(new UserExportRow
                    {
                        Username = user.Username,
                        Role = user.Role,
                        FotoWajah = filename,
                        WaktuDaftar = user.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
                    });
                }

                string excelPath = Path.Combine(folder, "DataPengguna.xlsx");
                MiniExcel.SaveAs(excelPath, exportRows, overwriteFile: true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Gagal sinkronisasi user ke Excel: {ex.Message}");
            }
        }

        // Method to automatically update district risks in Excel
        public static void SyncDistrictsToExportFolder(List<TsunamiArea> areas)
        {
            try
            {
                string folder = GetExportFolder();
                string excelPath = Path.Combine(folder, "LaporanSimulasiTsunami.xlsx");
                TsunamiExporter.ExportToExcel(excelPath, areas);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Gagal sinkronisasi kecamatan ke Excel: {ex.Message}");
            }
        }
    }
}
