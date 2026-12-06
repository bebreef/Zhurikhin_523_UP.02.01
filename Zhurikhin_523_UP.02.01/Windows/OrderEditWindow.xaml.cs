using System;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using Zhurikhin_523_UP._02._01.Pages;

namespace Zhurikhin_523_UP._02._01.Windows
{
    /// <summary>Форма заказа с редактируемым составом из нескольких товаров</summary>
    public partial class OrderEditWindow : Window
    {
        public class Line
        {
            public double ProductID { get; set; }
            public string Article { get; set; }
            public int Quantity { get; set; }
            public string Caption => Article + " — " + Quantity + " шт.";
        }

        private readonly double? orderId;
        private readonly ObservableCollection<Line> lines = new ObservableCollection<Line>();

        public OrderEditWindow(double? id)
        {
            InitializeComponent();
            orderId = id;
            Title = id.HasValue ? "Редактировать заказ № " + id : "Добавить заказ";
            var context = Core.Context;
            LinesBox.ItemsSource = lines;
            ProductBox.ItemsSource = context.Products_.AsNoTracking().OrderBy(p => p.Article).ToList();
            StatusBox.ItemsSource = context.Statuses_.OrderBy(s => s.StatusName).ToList();
            PickupBox.ItemsSource = context.PVZs_.OrderBy(p => p.Address).ToList();
            ClientBox.ItemsSource = context.Users_.Where(u => u.Roles_.RoleName == "Авторизованный клиент"
                || context.Orders_.Any(o => o.ID == id && o.UserID == u.ID))
                .OrderBy(u => u.FullName).Select(u => new { u.ID, u.FullName }).ToList();
            OrderDateBox.SelectedDate = DateTime.Today;
            if (!id.HasValue)
                return;
            var order = context.Orders_.AsNoTracking().Single(o => o.ID == id);
            StatusBox.SelectedValue = order.StatusID;
            PickupBox.SelectedValue = order.PVZID;
            ClientBox.SelectedValue = order.UserID;
            CodeBox.Text = order.Code.ToString();
            OrderDateBox.SelectedDate = order.OrderDate;
            DeliveryDateBox.SelectedDate = order.DeliveryDate;
            foreach (var item in context.OrderProducts_.AsNoTracking().Include(i => i.Products_).Where(i => i.OrderID == id).OrderBy(i => i.ID))
                lines.Add(new Line { ProductID = item.ProductID.Value, Article = item.Products_.Article, Quantity = (int)(item.Quantity ?? 0) });
        }

        private void AddLine_Click(object sender, RoutedEventArgs e)
        {
            int quantity;
            var product = ProductBox.SelectedItem as Products_;
            if (product == null || !int.TryParse(QuantityBox.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Выберите артикул и введите положительное целое количество.", "Позиция заказа", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var existing = lines.FirstOrDefault(l => l.ProductID == product.ID);
            var line = new Line { Article = product.Article, ProductID = product.ID, Quantity = quantity };
            if (existing == null)
                lines.Add(line);
            else
                lines[lines.IndexOf(existing)] = line;
        }

        private void RemoveLine_Click(object sender, RoutedEventArgs e)
        {
            var selected = LinesBox.SelectedItem as Line;
            if (selected != null)
                lines.Remove(selected);
        }

        /// <summary>Записывает заказ и его позиции за одно сохранение. Отмена формы не изменяет заказ</summary>
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int code;
                if (lines.Count == 0 || StatusBox.SelectedValue == null || PickupBox.SelectedValue == null || ClientBox.SelectedValue == null)
                    throw new ArgumentException("Добавьте позицию и выберите статус, пункт выдачи и клиента.");
                if (!OrderDateBox.SelectedDate.HasValue || !DeliveryDateBox.SelectedDate.HasValue || DeliveryDateBox.SelectedDate < OrderDateBox.SelectedDate)
                    throw new ArgumentException("Укажите обе даты. Дата выдачи должна быть не раньше даты заказа.");
                if (!int.TryParse(CodeBox.Text, out code) || code < 0)
                    throw new ArgumentException("Введите числовой код получения.");
                SaveOrder(code);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                Core.Reset();
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        /// <summary>
        /// Для нового заказа создаёт запись, для существующего заменяет состав.
        /// Заказ и все его позиции сохраняются вместе.
        /// </summary>
        /// <param name="code">Код получения из формы заказа.</param>
        private void SaveOrder(int code)
        {
            var db = Core.Context;
            Orders_ order;

            if (orderId == null)
            {
                order = new Orders_();
                order.ID = (db.Orders_.Max(o => (double?)o.ID) ?? 0) + 1;
                db.Orders_.Add(order);
            }
            else
            {
                order = db.Orders_.Find(orderId.Value);
                if (order == null)
                    throw new Exception("Заказ уже удалён.");

                var oldItems = db.OrderProducts_.Where(i => i.OrderID == orderId).ToList();
                db.OrderProducts_.RemoveRange(oldItems);
            }

            order.OrderDate = OrderDateBox.SelectedDate;
            order.DeliveryDate = DeliveryDateBox.SelectedDate;
            order.PVZID = (double)PickupBox.SelectedValue;
            order.UserID = (double)ClientBox.SelectedValue;
            order.StatusID = (double)StatusBox.SelectedValue;
            order.Code = code;

            double nextId = (db.OrderProducts_.Max(i => (double?)i.ID) ?? 0) + 1;
            foreach (var line in lines)
            {
                var item = new OrderProducts_();
                item.ID = nextId;
                item.OrderID = order.ID;
                item.ProductID = line.ProductID;
                item.Quantity = line.Quantity;
                db.OrderProducts_.Add(item);
                nextId++;
            }
            db.SaveChanges();
        }
    }
}
