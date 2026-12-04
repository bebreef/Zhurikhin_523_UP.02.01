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
            var rows = Core.Context.Orders.AsNoTracking().OrderBy(o => o.ID)
                .Select(o => new { o.ID, o.Status.StatusName, o.PVZs.Address, o.OrderDate, o.DeliveryDate }).ToList();
            var items = Core.Context.OrderItems.AsNoTracking().OrderBy(i => i.ID)
                .Select(i => new { i.OrderID, i.ItemID }).ToList().ToLookup(i => i.OrderID);
            OrderList.ItemsSource = rows.Select(o => new
            {
                o.ID, o.StatusName, o.Address, o.OrderDate, o.DeliveryDate,
                Articles = string.Join(", ", items[o.ID].Select(i => i.ItemID))
            }).ToList();
            OrderList.SelectedValuePath = "ID";
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
        private void Add_Click(object sender, RoutedEventArgs e) => Edit(null);
        private void Edit_Click(object sender, MouseButtonEventArgs e)
        {
            if (ItemsControl.ContainerFromElement(OrderList, e.OriginalSource as DependencyObject) != null && OrderList.SelectedValue is int)
                Edit((int)OrderList.SelectedValue);
        }

        private void Edit(int? id)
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
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!admin)
                return;
            if (!(OrderList.SelectedValue is int))
            {
                MessageBox.Show("Выберите заказ в списке.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            int id = (int)OrderList.SelectedValue;
            if (MessageBox.Show("Удалить заказ № " + id + " вместе с его позициями?", "Удаление заказа", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                var db = Core.Context;
                var order = db.Orders.Find(id);
                if (order == null)
                    throw new InvalidOperationException("Заказ уже удалён.");

                var items = db.OrderItems.Where(item => item.OrderID == id).ToList();
                db.OrderItems.RemoveRange(items);
                db.Orders.Remove(order);
                try
                {
                    db.SaveChanges();
                }
                finally
                {
                    foreach (var item in items)
                        db.Entry(item).State = EntityState.Detached;
                    db.Entry(order).State = EntityState.Detached;
                }
                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
