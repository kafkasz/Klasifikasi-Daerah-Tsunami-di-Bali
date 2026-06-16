using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace KlasifikasiDaerahTsunami
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            string user = EntryUsername.Text?.Trim();
            string pass = EntryPassword.Text;

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                await DisplayAlert("Gagal", "Username dan password wajib diisi.", "OK");
                return;
            }

            var userRecord = UserDatabase.GetUser(user);
            if (userRecord == null)
            {
                await DisplayAlert("Ditolak", "Username tidak ditemukan!", "OK");
                return;
            }

            if (pass != userRecord.Password)
            {
                await DisplayAlert("Ditolak", "Password salah!", "OK");
                return;
            }

            Application.Current.MainPage = new FaceVerificationPage(userRecord.Username, userRecord.Role);
        }

        private void OnGoToRegisterClicked(object sender, EventArgs e)
        {
            Application.Current.MainPage = new RegisterPage();
        }
    }
}   