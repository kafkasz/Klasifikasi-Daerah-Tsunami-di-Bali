using Microsoft.Maui.Controls;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using OpenCvSharp;

namespace KlasifikasiDaerahTsunami
{
    public partial class FaceVerificationPage : ContentPage
    {
        private string _username;
        private string _role;
        private string _dbPhotoPath;
        private bool _isScanning = false;

        public FaceVerificationPage(string username, string role)
        {
            InitializeComponent();
            _username = username;
            _role = role;

            var userRecord = UserDatabase.GetUser(_username);
            _dbPhotoPath = userRecord?.FaceImagePath ?? string.Empty;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            var status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status == PermissionStatus.Granted)
            {
                try
                {
                    var cameras = await Camera.GetAvailableCameras(CancellationToken.None);
                    if (cameras.Count > 0)
                    {
                        Camera.SelectedCamera = cameras[0];
                        await Camera.StartCameraPreview(CancellationToken.None);

                        _isScanning = false; // Reset flag
                        StartAutoCaptureLoop();
                    }
                    else
                    {
                        LabelStatus.Text = "Kamera tidak ditemukan. Silakan gunakan galeri.";
                        LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Red;
                    }
                }
                catch (Exception ex)
                {
                    LabelStatus.Text = "Gagal memulai preview kamera: " + ex.Message;
                    LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Red;
                }
            }
            else
            {
                LabelStatus.Text = "Izin kamera ditolak. Silakan gunakan galeri.";
                LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Red;
            }
        }

        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
            _isScanning = false;
            try
            {
                Camera.StopCameraPreview();
            }
            catch
            {
                // ignore
            }
        }

        private async Task<string> LoadCascadeFileAsync()
        {
            string localPath = Path.Combine(FileSystem.CacheDirectory, "haarcascade_frontalface_default.xml");
            if (!File.Exists(localPath))
            {
                using Stream stream = await FileSystem.OpenAppPackageFileAsync("haarcascade_frontalface_default.xml");
                using FileStream localStream = File.Create(localPath);
                await stream.CopyToAsync(localStream);
            }
            return localPath;
        }

        private async void StartAutoCaptureLoop()
        {
            if (_isScanning) return;
            _isScanning = true;

            Dispatcher.Dispatch(() =>
            {
                LabelStatus.Text = "Memindai wajah Anda di kamera...";
                LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Black;
            });

            await Task.Delay(1000); // Tunggu kamera stabil

            while (_isScanning)
            {
                try
                {
                    using Stream stream = await Camera.CaptureImage(CancellationToken.None);
                    if (stream != null && stream.Length > 0)
                    {
                        using var ms = new MemoryStream();
                        await stream.CopyToAsync(ms);
                        byte[] bytes = ms.ToArray();

                        using var mat = Cv2.ImDecode(bytes, ImreadModes.Color);
                        if (mat != null && !mat.Empty())
                        {
                            bool success = await ProcessFrameAsync(mat);
                            if (success)
                            {
                                _isScanning = false;
                                break;
                            }
                        }
                    }
                }
                catch
                {
                    // abaikan error capture
                }

                await Task.Delay(1500); // Scan setiap 1.5 detik
            }
        }

        private async Task<bool> ProcessFrameAsync(Mat newMat)
        {
            if (!File.Exists(_dbPhotoPath))
            {
                Dispatcher.Dispatch(() =>
                {
                    LabelStatus.Text = "Foto database tidak ditemukan!";
                    LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Red;
                });
                return false;
            }

            // Load database image
            using var dbMat = Cv2.ImRead(_dbPhotoPath, ImreadModes.Color);
            if (dbMat.Empty() || newMat.Empty())
                return false;

            // Load cascade classifier XML model
            string cascadePath = await LoadCascadeFileAsync();
            using var cascade = new CascadeClassifier(cascadePath);

            // Convert to Grayscale for face detection
            using var dbGray = new Mat();
            using var newGray = new Mat();
            Cv2.CvtColor(dbMat, dbGray, ColorConversionCodes.BGR2GRAY);
            Cv2.CvtColor(newMat, newGray, ColorConversionCodes.BGR2GRAY);

            // Detect faces
            var dbFaces = cascade.DetectMultiScale(dbGray, scaleFactor: 1.1, minNeighbors: 3);
            var newFaces = cascade.DetectMultiScale(newGray, scaleFactor: 1.1, minNeighbors: 3);

            if (dbFaces.Length == 0 || newFaces.Length == 0)
            {
                // Wajah belum terdeteksi, terus scan
                return false;
            }

            // Crop the first detected face from both images
            using var dbFace = new Mat(dbGray, dbFaces[0]);
            using var newFace = new Mat(newGray, newFaces[0]);

            // Resize to normalized size
            using var dbFaceResized = new Mat();
            using var newFaceResized = new Mat();
            Cv2.Resize(dbFace, dbFaceResized, new OpenCvSharp.Size(128, 128));
            Cv2.Resize(newFace, newFaceResized, new OpenCvSharp.Size(128, 128));

            // Normalization using Histogram Equalization to handle lighting differences
            Cv2.EqualizeHist(dbFaceResized, dbFaceResized);
            Cv2.EqualizeHist(newFaceResized, newFaceResized);

            // Method 1: Pixel absolute difference similarity
            using var diff = new Mat();
            Cv2.Absdiff(dbFaceResized, newFaceResized, diff);
            double avgDiff = Cv2.Mean(diff).Val0;
            double pixelSimilarity = (1.0 - (avgDiff / 255.0)) * 100.0;

            // Method 2: Histogram Correlation
            using var histDb = new Mat();
            using var histNew = new Mat();
            int[] histSize = { 256 };
            Rangef[] ranges = { new Rangef(0f, 256f) };
            Cv2.CalcHist(new[] { dbFaceResized }, new[] { 0 }, null, histDb, 1, histSize, ranges);
            Cv2.CalcHist(new[] { newFaceResized }, new[] { 0 }, null, histNew, 1, histSize, ranges);

            Cv2.Normalize(histDb, histDb, 0, 1, NormTypes.MinMax);
            Cv2.Normalize(histNew, histNew, 0, 1, NormTypes.MinMax);

            double histCorrelation = Cv2.CompareHist(histDb, histNew, HistCompMethods.Correl);
            double histSimilarity = Math.Max(0.0, histCorrelation) * 100.0;

            // Combined similarity percentage
            double similarity = (pixelSimilarity + histSimilarity) / 2.0;

            if (similarity >= 40.0)
            {
                byte[] capturedBytes = newMat.ToBytes(".png");

                Dispatcher.Dispatch(async () =>
                {
                    try
                    {
                        Camera.StopCameraPreview();
                    }
                    catch { }

                    Camera.IsVisible = false;
                    CameraPreview.Source = ImageSource.FromStream(() => new MemoryStream(capturedBytes));
                    CameraPreview.IsVisible = true;

                    LabelStatus.Text = $"Verifikasi Cocok! Kemiripan: {similarity:F1}%";
                    LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Green;

                    LabelMatchScore.Text = $"{similarity:F1}%";
                    LabelMatchStatus.Text = "Terverifikasi";
                    LabelMatchStatus.TextColor = Microsoft.Maui.Graphics.Colors.Green;

                    BtnLanjut.IsVisible = true;
                });

                return true;
            }
            else
            {
                Dispatcher.Dispatch(() =>
                {
                    LabelStatus.Text = $"Mencocokkan... (Kemiripan rendah: {similarity:F1}%)";
                    LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Orange;

                    LabelMatchScore.Text = $"{similarity:F1}%";
                    LabelMatchStatus.Text = "Kemiripan Rendah";
                    LabelMatchStatus.TextColor = Microsoft.Maui.Graphics.Colors.Orange;
                });
                return false;
            }
        }

        private async void OnResetCameraClicked(object sender, EventArgs e)
        {
            BtnLanjut.IsVisible = false;
            CameraPreview.IsVisible = false;
            Camera.IsVisible = true;

            LabelMatchScore.Text = "—";
            LabelMatchStatus.Text = "Menunggu scan...";
            LabelMatchStatus.TextColor = Microsoft.Maui.Graphics.Color.FromArgb("#94A3B8");

            try
            {
                var status = await Permissions.RequestAsync<Permissions.Camera>();
                if (status == PermissionStatus.Granted)
                {
                    var cameras = await Camera.GetAvailableCameras(CancellationToken.None);
                    if (cameras.Count > 0)
                    {
                        Camera.SelectedCamera = cameras[0];
                        await Camera.StartCameraPreview(CancellationToken.None);
                        _isScanning = false;
                        StartAutoCaptureLoop();
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "Gagal memulai kamera: " + ex.Message, "OK");
            }
        }

        private async void OnVerifyFromGalleryClicked(object sender, EventArgs e)
        {
            try
            {
                var photo = await MediaPicker.Default.PickPhotoAsync();
                if (photo != null)
                {
                    _isScanning = false;
                    try
                    {
                        Camera.StopCameraPreview();
                    }
                    catch { }

                    using var mat = Cv2.ImRead(photo.FullPath, ImreadModes.Color);
                    if (mat != null && !mat.Empty())
                    {
                        Camera.IsVisible = false;
                        CameraPreview.Source = ImageSource.FromFile(photo.FullPath);
                        CameraPreview.IsVisible = true;

                        bool success = await ProcessFrameAsync(mat);
                        if (!success)
                        {
                            await DisplayAlert("Verifikasi Gagal", "Wajah tidak cocok dengan database atau wajah tidak terdeteksi pada gambar.", "OK");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "Terjadi kesalahan saat memilih foto: " + ex.Message, "OK");
            }
        }

        private void OnNextClicked(object sender, EventArgs e)
        {
            if (_role == "Petugas")
            {
                Application.Current.MainPage = new PetugasDashboardPage();
            }
            else
            {
                Application.Current.MainPage = new MasyarakatDashboardPage();
            }
        }

        private void OnCancelClicked(object sender, EventArgs e)
        {
            Application.Current.MainPage = new MainPage();
        }
    }
}