# Sistem Klasifikasi Daerah Risiko Tsunami Bali 🌊

Aplikasi desktop berbasis **.NET MAUI 9** untuk mengklasifikasikan tingkat risiko tsunami pada **57 kecamatan di Pulau Bali** menggunakan **Artificial Neural Network (ANN)** dan **Fuzzy Logic**.

---

## ✨ Fitur Utama

- 🤖 **Klasifikasi AI** — ANN + Fuzzy Logic menghasilkan skor risiko (1–10) dan kategori: AMAN / WASPADA / SIAGA / BAHAYA
- 👤 **Verifikasi Wajah** — Login aman menggunakan OpenCV + Haar Cascade face recognition
- 🗺️ **Peta Interaktif** — Visualisasi risiko 57 kecamatan Bali di peta Leaflet.js nyata
- 💬 **Chatbot AI** — Tanya jawab informasi tsunami berbasis Google Gemini AI
- 📊 **Auto-Export Excel** — Data otomatis tersimpan ke file `.xlsx` saat ada perubahan
- 👥 **Multi-Role** — Dashboard terpisah untuk **Petugas** dan **Masyarakat**

---

## 🛠️ Teknologi

| Teknologi | Versi | Fungsi |
|-----------|-------|--------|
| .NET MAUI | 9.0 | Framework aplikasi |
| C# | 13 | Bahasa pemrograman |
| OpenCvSharp4 | 4.13.0 | Face recognition |
| Google Generative AI | 3.6.6 | Chatbot Gemini |
| Leaflet.js | 1.9.4 | Peta interaktif |
| MiniExcel | 1.31.3 | Export Excel |
| SkiaSharp | 3.119.2 | Render grafis |

---

## 📋 Parameter Risiko

| Parameter | Satuan | Keterangan |
|-----------|--------|------------|
| Jarak Pantai | km | Semakin dekat = risiko lebih tinggi |
| Elevasi/Ketinggian | mdpl | Semakin rendah = risiko lebih tinggi |
| Kepadatan Penduduk | jiwa/km² | Semakin padat = risiko lebih tinggi |
| Jalur Evakuasi | Kategori | Buruk/Kurang/Sedang/Baik |

---

## 🚀 Cara Menjalankan

### Prasyarat
- Visual Studio 2022 (versi 17.8+)
- .NET MAUI Workload (`dotnet workload install maui`)
- Windows 10 versi 19041 atau lebih baru

### Langkah
1. Clone repository ini
2. Buka `KlasifikasiDaerahTsunami.sln` di Visual Studio
3. Pilih target `net9.0-windows10.0.19041.0`
4. Jalankan dengan `F5` atau `Ctrl+F5`

---

## 🗂️ Struktur Proyek

```
KlasifikasiDaerahTsunami/
├── MainPage.xaml(.cs)              # Halaman Login
├── RegisterPage.xaml(.cs)          # Halaman Registrasi
├── FaceVerificationPage.xaml(.cs)  # Verifikasi Wajah OpenCV
├── PetugasDashboardPage.xaml(.cs)  # Dashboard Petugas
├── MasyarakatDashboardPage.xaml(.cs) # Dashboard Masyarakat
├── TsunamiClassifierAI.cs          # ANN + Fuzzy Logic Engine
├── TsunamiDatabase.cs              # Manajemen data kecamatan
├── TsunamiData.cs                  # Dataset 57 kecamatan Bali
├── TsunamiArea.cs                  # Model data
├── TsunamiExporter.cs              # Export XLSX & JPG
├── TsunamiStorageHelper.cs         # Helper penyimpanan file
├── UserDatabase.cs                 # Database pengguna
├── GeminiService.cs                # Integrasi Gemini AI
└── Resources/Raw/
    ├── map_bali.html               # Peta Leaflet.js interaktif
    └── haarcascade_frontalface_default.xml
```

---

## ⚠️ Catatan

- Aplikasi saat ini dioptimalkan untuk **Windows Desktop**
- Peta interaktif memerlukan **koneksi internet** (CDN Leaflet.js)
- Chatbot Gemini memerlukan **API Key** yang valid di `GeminiService.cs`

---

## 📝 Lisensi

Proyek ini dikembangkan untuk keperluan akademis / tugas akhir.

---

*Dibuat dengan ❤️ menggunakan .NET MAUI + Google Gemini AI*
