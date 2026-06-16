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
    public partial class RegisterPage : ContentPage
    {
        private byte[]? _faceData;
        private bool _isScanning = false;

        public RegisterPage()
        {
            InitializeComponent();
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
                LabelStatus.Text = "Mencari wajah Anda di kamera...";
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
                            bool faceDetected = await ProcessFrameAsync(mat);
                            if (faceDetected)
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

        private async Task<bool> ProcessFrameAsync(Mat mat)
        {
            string cascadePath = await LoadCascadeFileAsync();
            using var cascade = new CascadeClassifier(cascadePath);

            using var gray = new Mat();
            Cv2.CvtColor(mat, gray, ColorConversionCodes.BGR2GRAY);

            var faces = cascade.DetectMultiScale(gray, scaleFactor: 1.1, minNeighbors: 3);

            if (faces.Length > 0)
            {
                _faceData = mat.ToBytes(".png");

                Dispatcher.Dispatch(async () =>
                {
                    try
                    {
                        Camera.StopCameraPreview();
                    }
                    catch { }

                    Camera.IsVisible = false;
                    CameraPreview.Source = ImageSource.FromStream(() => new MemoryStream(_faceData));
                    CameraPreview.IsVisible = true;

                    LabelStatus.Text = "Wajah berhasil terdeteksi! Siap didaftarkan.";
                    LabelStatus.TextColor = Microsoft.Maui.Graphics.Colors.Green;
                });

                return true;
            }

            return false;
        }

        private async void OnResetCameraClicked(object sender, EventArgs e)
        {
            _faceData = null;
            CameraPreview.IsVisible = false;
            Camera.IsVisible = true;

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

        private async void OnPickFaceClicked(object sender, EventArgs e)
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
                            await DisplayAlert("Pendaftaran Gagal", "Wajah tidak terdeteksi dari foto galeri yang dipilih.", "OK");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "Terjadi kesalahan saat memilih foto: " + ex.Message, "OK");
            }
        }

        private async void OnRegisterClicked(object sender, EventArgs e)
        {
            string user = EntryUsername.Text?.Trim();
            string pass = EntryPassword.Text;

            if (string.IsNullOrEmpty(user) ||
                string.IsNullOrEmpty(pass) ||
                PickerRole.SelectedIndex == -1 ||
                _faceData == null)
            {
                await DisplayAlert("Gagal", "Semua data termasuk role dan foto wajah wajib diisi.", "OK");
                return;
            }

            string selectedRole = PickerRole.SelectedItem.ToString();

            bool success = UserDatabase.RegisterUser(user, pass, selectedRole, _faceData);
            if (!success)
            {
                await DisplayAlert("Gagal", "Username sudah digunakan atau terjadi kesalahan data.", "OK");
                return;
            }

            await DisplayAlert("Sukses", $"User {user} berhasil didaftarkan sebagai {selectedRole}.", "OK");

            Application.Current.MainPage = new MainPage();
        }

        private void OnBackToLoginClicked(object sender, EventArgs e)
        {
            Application.Current.MainPage = new MainPage();
        }
    }
}