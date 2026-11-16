using motoriko_wpf2.Models;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace motoriko_wpf2.Pages
{
    public partial class Autho : Page
    {
        int click;

        public Autho()
        {
            InitializeComponent();
            click = 0;
        }

        private void btnEnterGuest_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Client(null, null));
        }

        private void GenerateCaptcha()
        {
            tblCaptcha.Visibility = Visibility.Visible;
            tbCaptcha.Visibility = Visibility.Visible;

            string captchaText = motoriko_wpf2.Services.CaptchaGenerator.GenerateCaptchaText(6);
            tblCaptcha.Text = captchaText;
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            click += 1;
            string login = tbLogin.Text.Trim();
            string password = tbPassword.Text.Trim();

            string hashedPassword = motoriko_wpf2.Services.Hash.HashPassword(password);

            var db = motoriko_wpf2.Services.Helper.GetContext();

            var user = db.Users.FirstOrDefault(x => x.Login == login && x.PasswordHash == hashedPassword);

            if (click == 1)
            {
                if (user != null)
                {
                    MessageBox.Show("Вы вошли под: " + user.Role);
                    LoadPage(user.Role, user);
                }
                else
                {
                    MessageBox.Show("Вы ввели логин или пароль неверно!");
                    GenerateCaptcha();
                }
            }
            else if (click > 1)
            {
                if (user != null && tbCaptcha.Text == tblCaptcha.Text)
                {
                    MessageBox.Show("Вы вошли под: " + user.Role);
                    LoadPage(user.Role, user);
                }
                else
                {
                    MessageBox.Show("Введите данные заново!");
                }
            }
        }

        private void LoadPage(string _role, Users user)
        {
            click = 0;
            switch (_role)
            {
                case "Клиент":
                case "Диспетчер":
                    NavigationService.Navigate(new Client(user, _role));
                    break;
            }
        }
    }
}