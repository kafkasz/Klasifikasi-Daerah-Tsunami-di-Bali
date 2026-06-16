using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace KlasifikasiDaerahTsunami
{
    public static class GeminiService
    {
        // Masukkan API Key Gemini asli di sini
        private const string API_KEY = "MASUKKAN_API_KEY_DI_SINI";

        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        public static async Task<string?> GetAnswerAsync(string question, string? customApiKey = null)
        {
            string? apiKey = customApiKey;

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            }

            // Coba baca dari file apikey.txt di Resources/Raw jika ada
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey == "MASUKKAN_API_KEY_DI_SINI")
            {
                try
                {
                    using var stream = await Microsoft.Maui.Storage.FileSystem.OpenAppPackageFileAsync("apikey.txt");
                    using var reader = new System.IO.StreamReader(stream);
                    string fileKey = (await reader.ReadToEndAsync())?.Trim() ?? "";
                    if (!string.IsNullOrWhiteSpace(fileKey))
                    {
                        apiKey = fileKey;
                    }
                }
                catch
                {
                    // Abaikan jika file tidak ditemukan
                }
            }

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                apiKey = API_KEY;
            }

            if (string.IsNullOrWhiteSpace(apiKey) || 
                apiKey == "MASUKKAN_API_KEY_DI_SINI" || 
                apiKey.StartsWith("MASUKKAN_API_KEY"))
            {
                return null;
            }

            string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            string systemContext =
                "Kamu adalah asisten mitigasi bencana tsunami di Indonesia. " +
                "Jawab pertanyaan pengguna dengan bahasa Indonesia yang singkat, jelas, dan mudah dipahami. " +
                "Fokus pada topik tsunami, gempa bumi, evakuasi, risiko daerah, mitigasi, dan kesiapsiagaan bencana.";

            string fullPrompt = $"{systemContext}\n\nPertanyaan pengguna: {question}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = fullPrompt }
                        }
                    }
                }
            };

            string jsonPayload = JsonSerializer.Serialize(requestBody);

            var content = new StringContent(
                jsonPayload,
                Encoding.UTF8,
                "application/json"
            );

            try
            {
                HttpResponseMessage response = await _httpClient.PostAsync(url, content);
                string responseJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    string errorMessage = $"HTTP {response.StatusCode}";
                    try
                    {
                        using var errDoc = JsonDocument.Parse(responseJson);
                        if (errDoc.RootElement.TryGetProperty("error", out var errorEl) &&
                            errorEl.TryGetProperty("message", out var msgEl))
                        {
                            errorMessage = msgEl.GetString() ?? errorMessage;
                        }
                    }
                    catch { }
                    throw new Exception(errorMessage);
                }

                using var doc = JsonDocument.Parse(responseJson);
                var root = doc.RootElement;

                if (root.TryGetProperty("candidates", out var candidates) &&
                    candidates.GetArrayLength() > 0)
                {
                    var candidate = candidates[0];

                    if (candidate.TryGetProperty("content", out var contentObj) &&
                        contentObj.TryGetProperty("parts", out var parts) &&
                        parts.GetArrayLength() > 0)
                    {
                        return parts[0].GetProperty("text").GetString()?.Trim();
                    }
                }

                throw new Exception("Format respons API tidak dikenali atau kosong.");
            }
            catch (Exception ex)
            {
                throw new Exception($"Gagal menghubungi Gemini: {ex.Message}", ex);
            }
        }
    }
}
