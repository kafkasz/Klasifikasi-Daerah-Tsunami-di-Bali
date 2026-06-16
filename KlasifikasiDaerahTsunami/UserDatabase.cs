using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace KlasifikasiDaerahTsunami
{
    public class UserRecord
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty; // "Masyarakat" atau "Petugas"
        public string FaceImagePath { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public static class UserDatabase
    {
        private static readonly string DbPath = Path.Combine(FileSystem.AppDataDirectory, "users_database.json");
        private static readonly object LockObj = new object();

        static UserDatabase()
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
                        var defaultUsers = new List<UserRecord>
                        {
                            new UserRecord
                            {
                                Username = "admin",
                                Password = "admin",
                                Role = "Petugas",
                                FaceImagePath = ""
                            },
                            new UserRecord
                            {
                                Username = "masyarakat",
                                Password = "123",
                                Role = "Masyarakat",
                                FaceImagePath = ""
                            }
                        };
                        SaveUsersInternal(defaultUsers);
                    }

                    // Pastikan folder ekspor sinkron saat database diinisialisasi
                    var users = GetAllUsers();
                    TsunamiStorageHelper.SyncUsersToExportFolder(users);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Gagal menginisialisasi database: {ex.Message}");
                }
            }
        }

        public static List<UserRecord> GetAllUsers()
        {
            lock (LockObj)
            {
                try
                {
                    if (!File.Exists(DbPath))
                        return new List<UserRecord>();

                    string json = File.ReadAllText(DbPath);
                    return JsonSerializer.Deserialize<List<UserRecord>>(json) ?? new List<UserRecord>();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Gagal membaca database: {ex.Message}");
                    return new List<UserRecord>();
                }
            }
        }

        public static UserRecord? GetUser(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;

            var users = GetAllUsers();
            return users.Find(u => u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static bool RegisterUser(string username, string password, string role, byte[]? faceData)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(role))
                return false;

            lock (LockObj)
            {
                var users = GetAllUsers();
                if (users.Exists(u => u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    return false; // User sudah terdaftar
                }

                string faceImagePath = string.Empty;
                if (faceData != null && faceData.Length > 0)
                {
                    try
                    {
                        faceImagePath = Path.Combine(FileSystem.AppDataDirectory, $"{username.Trim().ToLower()}_face.png");
                        File.WriteAllBytes(faceImagePath, faceData);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Gagal menyimpan data wajah: {ex.Message}");
                        return false;
                    }
                }

                var newUser = new UserRecord
                {
                    Username = username.Trim(),
                    Password = password,
                    Role = role,
                    FaceImagePath = faceImagePath,
                    CreatedAt = DateTime.Now
                };

                users.Add(newUser);
                SaveUsersInternal(users);

                // Sinkronisasi otomatis daftar user ke berkas Excel dan salin foto wajah
                TsunamiStorageHelper.SyncUsersToExportFolder(users);

                return true;
            }
        }

        private static void SaveUsersInternal(List<UserRecord> users)
        {
            try
            {
                string json = JsonSerializer.Serialize(users, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(DbPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Gagal menulis database: {ex.Message}");
            }
        }
    }
}
