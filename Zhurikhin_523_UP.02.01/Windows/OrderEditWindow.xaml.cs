using System;
using System.Collections.ObjectModel;
using System.Data;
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
            public string Article { get; set; }
            public int Quantity { get; set; }
            public string Caption => Article + " — " + Quantity + " шт.";
        }

        private readonly int? orderId;
        private readonly ObservableCollection<Line> lines = new ObservableCollection<Line>();

        public OrderEditWindow(int? id)
        {
            InitializeComponent();
            orderId = id;
            Title = id.HasValue ? "Редактировать заказ № " + id : "Добавить заказ";
            var context = Core.Context;
            LinesBox.ItemsSource = lines;
            ProductBox.ItemsSource = context.Products.OrderBy(p => p.ID).Select(p => new { p.ID }).ToList();
            StatusBox.ItemsSource = context.Status.OrderBy(s => s.StatusName).ToList();
            PickupBox.ItemsSource = context.PVZs.OrderBy(p => p.Address).ToList();
            ClientBox.ItemsSource = context.Users.Where(u => u.UserRoles.RoleName == "Авторизованный клиент"
                || context.Orders.Any(o => o.ID == id && o.ClientID == u.ID))
                .OrderBy(u => u.FullName).Select(u => new { u.ID, u.FullName }).ToList();
            OrderDateBox.SelectedDate = DateTime.Today;
            if (!id.HasValue)
                return;
            var order = context.Orders.AsNoTracking().Single(o => o.ID == id);
            StatusBox.SelectedValue = order.StatusID;
            PickupBox.SelectedValue = order.PVZID;
            ClientBox.SelectedValue = order.ClientID;
            CodeBox.Text = order.Code.ToString();
            OrderDateBox.SelectedDate = order.OrderDate;
            DeliveryDateBox.SelectedDate = order.DeliveryDate;
            foreach (var item in context.OrderItems.AsNoTracking().Where(i => i.OrderID == id).OrderBy(i => i.ID))
                lines.Add(new Line { Article = item.ItemID, Quantity = item.Quantity });
        }

        private void AddLine_Click(object sender, RoutedEventArgs e)
        {
            int quantity;
            string article = ProductBox.SelectedValue as string;
            if (article == null || !int.TryParse(QuantityBox.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Выберите артикул и введите положительное целое количество.", "Позиция заказа", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var existing = lines.FirstOrDefault(l => l.Article == article);
            var line = new Line { Article = article, Quantity = quantity };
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

        /// <summary>Записывает заказ и его позиции одной транзакцией. Отмена формы не изменяет заказ</summary>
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
                var db = Core.Context.Database;
                using (var tx = db.BeginTransaction(IsolationLevel.Serializable))
                {
                    int id = orderId ?? db.SqlQuery<int>("SELECT ISNULL(MAX(ID),0)+1 FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK)").Single();
                    string sql = orderId.HasValue
                        ? "UPDATE dbo.Orders SET OrderDate=@p1,DeliveryDate=@p2,PVZID=@p3,ClientID=@p4,Code=@p5,StatusID=@p6 WHERE ID=@p0"
                        : "INSERT dbo.Orders (ID,OrderDate,DeliveryDate,PVZID,ClientID,Code,StatusID) VALUES (@p0,@p1,@p2,@p3,@p4,@p5,@p6)";
                    if (db.ExecuteSqlCommand(sql, id, OrderDateBox.SelectedDate.Value, DeliveryDateBox.SelectedDate.Value,
                        PickupBox.SelectedValue, ClientBox.SelectedValue, code, StatusBox.SelectedValue) != 1)
                        throw new InvalidOperationException("Заказ уже удалён. Вернитесь к списку.");
                    db.ExecuteSqlCommand("DELETE dbo.OrderItems WHERE OrderID=@p0", id);
                    int next = db.SqlQuery<int>("SELECT ISNULL(MAX(ID),0)+1 FROM dbo.OrderItems WITH (UPDLOCK,HOLDLOCK)").Single();
                    foreach (var line in lines)
                    {
                        db.ExecuteSqlCommand("INSERT dbo.OrderItems (ID,OrderID,ItemID,Quantity) VALUES (@p0,@p1,@p2,@p3)",
                            next, id, line.Article, line.Quantity);
                        next++;
                    }
                    tx.Commit();
                }
                DialogResult = true;
            }
            catch (Exception ex) { MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
}
