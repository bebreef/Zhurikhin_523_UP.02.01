using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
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

        private async void SignIn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginBox.Text) || PasswordBox.Password.Length == 0)
            {
                MessageBox.Show("Введите логин и пароль.", "Вход", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            await OpenCatalog(false);
        }

        private async void Guest_Click(object sender, RoutedEventArgs e)
        {
            await OpenCatalog(true);
        }

        /// <summary>Проверяет учётные данные при обычном входе и загружает каталог.</summary>
        /// <param name="guest">При значении true каталог открывается в гостевом режиме.</param>
        /// <returns>Задача загрузки каталога и перехода к нему.</returns>
        private async Task OpenCatalog(bool guest)
        {
            LoginPanel.IsEnabled = false;
            try
            {
                string displayName = "Гость";
                string roleName = "";
                if (!guest)
                {
                    string login = LoginBox.Text.Trim();
                    var accounts = await (from user in Core.Context.Users
                                          join role in Core.Context.UserRoles on user.UserRoleID equals role.ID
                                          where user.Login == login
                                          select new { user.FullName, user.Password, role.RoleName }).ToListAsync();
                    var account = accounts.FirstOrDefault(user => user.Password == PasswordBox.Password);
                    if (account == null)
                    {
                        MessageBox.Show("Проверьте логин и пароль.", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    roleName = account.RoleName;
                    displayName = account.FullName + " · " + account.RoleName;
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
            finally
            {
                LoginPanel.IsEnabled = true;
            }
        }
    }
}

