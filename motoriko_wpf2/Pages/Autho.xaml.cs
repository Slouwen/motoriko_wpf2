using motoriko_wpf2.Models;
using motoriko_wpf2.Services;
using motoriko_wpf2.Properties;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace motoriko_wpf2.Pages
{
    public partial class Autho : Page
    {
        private int failedAttempts = 0;
        private DispatcherTimer lockoutTimer;
        private DateTime lockoutEndTime;

        public Autho()
        {
            InitializeComponent();
            CheckPersistentLockout();
        }

        private void CheckPersistentLockout()
        {
            if (Settings.Default.LockoutEndTime > DateTime.Now)
            {
                lockoutEndTime = Settings.Default.LockoutEndTime;
                StartLockoutTimer();
                UpdateLockoutMessage();
            }
        }

        private void GenerateCaptcha()
        {
            tblCaptcha.Visibility = Visibility.Visible;
            tbCaptcha.Visibility = Visibility.Visible;

            string captchaText = CaptchaGenerator.GenerateCaptchaText(6);
            tblCaptcha.Text = captchaText;
            tbCaptcha.Text = string.Empty;
        }

        private void btnEnterGuest_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Client(null, null));
        }

        private void btnEnter_Click(object sender, RoutedEventArgs e)
        {
            string login = tbLogin.Text.Trim();
            string password = tbPassword.Text.Trim();

            var db = Helper.GetContext();

            if (tblCaptcha.Visibility == Visibility.Visible)
            {
                if (tbCaptcha.Text.Trim() != tblCaptcha.Text)
                {
                    db.LoginHistory.Add(new LoginHistory
                    {
                        UserLogin = login,
                        AttemptTime = DateTime.Now,
                        IsSuccess = false,
                        FailReason = "Неверная капча"
                    });
                    db.SaveChanges();

                    RegisterFailedAttempt();
                    return;
                }
            }

            string hashedPassword = Hash.HashPassword(password);
            var user = db.Users.FirstOrDefault(x => x.Login == login && x.PasswordHash == hashedPassword);

            db.LoginHistory.Add(new LoginHistory
            {
                UserLogin = login,
                AttemptTime = DateTime.Now,
                IsSuccess = user != null,
                FailReason = user == null ? "Неверный логин или пароль" : null
            });
            db.SaveChanges();

            if (user != null)
            {
                failedAttempts = 0;
                tblAttemptsLeft.Text = "";
                MessageBox.Show("Вы вошли под: " + user.Role);
                LoadPage(user.Role, user);
            }
            else
            {
                RegisterFailedAttempt();
            }
        }

        private void RegisterFailedAttempt()
        {
            failedAttempts++;

            if (failedAttempts >= 3)
            {
                StartLockout(30);
            }
            else
            {
                GenerateCaptcha();
                int left = 3 - failedAttempts;
                tblAttemptsLeft.Text = $"Осталось попыток: {left}";
                MessageBox.Show($"Неверные данные. {tblAttemptsLeft.Text}");
            }
        }

        private void StartLockout(int seconds)
        {
            lockoutEndTime = DateTime.Now.AddSeconds(seconds);

            Settings.Default.LockoutEndTime = lockoutEndTime;
            Settings.Default.Save();

            StartLockoutTimer();
        }

        private void StartLockoutTimer()
        {
            tbLogin.IsEnabled = false;
            tbPassword.IsEnabled = false;
            tbCaptcha.IsEnabled = false;
            btnEnter.IsEnabled = false;

            tblAttemptsLeft.Text = "";
            tbTimer.Visibility = Visibility.Visible;

            lockoutTimer = new DispatcherTimer();
            lockoutTimer.Interval = TimeSpan.FromSeconds(1);
            lockoutTimer.Tick += LockoutTimer_Tick;
            lockoutTimer.Start();

            UpdateLockoutMessage();
        }

        private void LockoutTimer_Tick(object sender, EventArgs e)
        {
            UpdateLockoutMessage();

            if (DateTime.Now >= lockoutEndTime)
            {
                lockoutTimer.Stop();
                EndLockout();
            }
        }

        private void UpdateLockoutMessage()
        {
            int secondsLeft = (int)Math.Ceiling((lockoutEndTime - DateTime.Now).TotalSeconds);
            if (secondsLeft < 0) secondsLeft = 0;
            tbTimer.Text = $"Превышено число попыток. Повторный ввод доступен через: {secondsLeft} сек.";
        }

        private void EndLockout()
        {
            tbLogin.IsEnabled = true;
            tbPassword.IsEnabled = true;
            tbCaptcha.IsEnabled = true;
            btnEnter.IsEnabled = true;

            tbTimer.Visibility = Visibility.Hidden;
            tbTimer.Text = "";

            failedAttempts = 0;
            tblAttemptsLeft.Text = "";

            Settings.Default.LockoutEndTime = DateTime.MinValue;
            Settings.Default.Save();

            GenerateCaptcha();
        }

        private void LoadPage(string _role, Users user)
        {
            switch (_role)
            {
                case "Клиент":
                case "Диспетчер":
                    NavigationService.Navigate(new Client(user, _role));
                    break;
            }
        }

        public void ResetFields()
        {
            tbLogin.Text = "";
            tbPassword.Text = "";
            tbCaptcha.Text = "";
            tblCaptcha.Text = "";
            tblAttemptsLeft.Text = "";
            failedAttempts = 0;

            tblCaptcha.Visibility = Visibility.Hidden;
            tbCaptcha.Visibility = Visibility.Hidden;
            tbTimer.Visibility = Visibility.Hidden;

            if (lockoutTimer != null && lockoutTimer.IsEnabled)
            {
                lockoutTimer.Stop();
                EndLockout();
            }
        }
    }
}