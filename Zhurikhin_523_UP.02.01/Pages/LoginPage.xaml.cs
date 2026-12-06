using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Zhurikhin_523_UP._02._01.Pages
{
    /// <summary>Страница выбора между гостевым входом и входом по учётной записи</summary>
    public partial class LoginPage : Page
    {
        /// <summary>Создаёт форму входа и подключает обработчик загрузки</summary>
        public LoginPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            while (NavigationService?.RemoveBackEntry() != null)
            {
            }
            LoginBox.Focus();
        }

        private void SignIn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginBox.Text) || PasswordBox.Password.Length == 0)
            {
                MessageBox.Show("Введите логин и пароль.", "Вход", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            OpenCatalog(false);
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            OpenCatalog(true);
        }

        /// <summary>Проверяет учётные данные при обычном входе и загружает каталог.</summary>
        /// <param name="guest">При значении true каталог открывается в гостевом режиме.</param>
        private void OpenCatalog(bool guest)
        {
            try
            {
                string displayName = "Гость";
                string roleName = "";
                if (!guest)
                {
                    string login = LoginBox.Text.Trim();
                    string password = PasswordBox.Password;
                    var account = Core.Context.Users_.Include(u => u.Roles_)
                        .FirstOrDefault(u => u.Login == login && u.Password == password);

                    if (account == null || account.Password != password || account.Roles_ == null)
                    {
                        MessageBox.Show("Проверьте логин и пароль.", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    roleName = account.Roles_.RoleName;
                    displayName = account.FullName + " · " + account.Roles_.RoleName;
                }

                var catalog = new CatalogPage(displayName, roleName);
                catalog.LoadProducts();
                PasswordBox.Clear();
                NavigationService.Navigate(catalog);
            }
            catch (Exception error)
            {
                MessageBox.Show("Не удалось открыть каталог. " + error.GetBaseException().Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
    }
}
