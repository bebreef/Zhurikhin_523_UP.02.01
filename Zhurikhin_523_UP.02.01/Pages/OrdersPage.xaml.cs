using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Zhurikhin_523_UP._02._01.Windows;

namespace Zhurikhin_523_UP._02._01.Pages
{
    /// <summary>Список заказов для менеджера и администратора</summary>
    public partial class OrdersPage : Page
    {
        private readonly bool admin;

        public OrdersPage(string user, bool admin)
        {
            InitializeComponent();
            this.admin = admin;
            UserLabel.Text = user;
            AddButton.Visibility = DeleteButton.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
            Reload();
        }

        private void Reload()
        {
            var orders = Core.Context.Orders_.AsNoTracking()
                .Include(o => o.Statuses_).Include(o => o.PVZs_)
                .Include(o => o.OrderProducts_.Select(i => i.Products_))
                .OrderBy(o => o.ID).ToList();

            OrderList.ItemsSource = orders.Select(o => new
            {
                o.ID,
                o.OrderDate,
                o.DeliveryDate,
                StatusName = o.Statuses_?.StatusName,
                Address = o.PVZs_?.Address,
                Articles = string.Join(", ", o.OrderProducts_.OrderBy(i => i.ID)
                    .Select(i => i.Products_?.Article))
            }).ToList();
            OrderList.SelectedValuePath = "ID";
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
        private void Add_Click(object sender, RoutedEventArgs e) => Edit(null);
        private void Edit_Click(object sender, MouseButtonEventArgs e)
        {
            if (ItemsControl.ContainerFromElement(OrderList, e.OriginalSource as DependencyObject) != null && OrderList.SelectedValue is double)
                Edit((double)OrderList.SelectedValue);
        }

        private void Edit(double? id)
        {
            if (!admin)
                return;
            try
            {
                var window = new OrderEditWindow(id) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() == true)
                    Reload();
            }
            catch (Exception ex)
            {
                Core.Reset();
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!admin)
                return;
            if (!(OrderList.SelectedValue is double))
            {
                MessageBox.Show("Выберите заказ в списке.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            double id = (double)OrderList.SelectedValue;
            if (MessageBox.Show("Удалить заказ № " + id + " вместе с его позициями?", "Удаление заказа", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                var db = Core.Context;
                var order = db.Orders_.Find(id);
                if (order == null)
                    throw new InvalidOperationException("Заказ уже удалён.");

                var items = db.OrderProducts_.Where(item => item.OrderID == id).ToList();
                db.OrderProducts_.RemoveRange(items);
                db.Orders_.Remove(order);
                db.SaveChanges();
                Reload();
            }
            catch (Exception ex)
            {
                Core.Reset();
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
