using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using System.IO;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Zhurikhin_523_UP._02._01.Windows;

namespace Zhurikhin_523_UP._02._01.Pages
{
    /// <summary>Каталог с поиском для сотрудников и редактированием для администратора</summary>
    public partial class CatalogPage : Page
    {
        private List<Products_> products;
        private readonly bool admin;
        private readonly bool staff;
        private readonly string displayName;

        public CatalogPage(string displayName, string role)
        {
            InitializeComponent();
            this.displayName = displayName;
            admin = role == "Администратор";
            staff = admin || role == "Менеджер";
            UserLabel.Text = displayName;
            ToolsPanel.Visibility = OrdersButton.Visibility = staff ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = DeleteButton.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
        }

        internal void LoadProducts()
        {
            if (staff && ManufacturerBox.ItemsSource == null)
            {
                var manufacturers = Core.Context.Manufacturers_.OrderBy(s => s.ManufacturerName)
                    .Select(s => s.ManufacturerName).ToList();
                manufacturers.Insert(0, "Все производители");
                ManufacturerBox.ItemsSource = manufacturers;
                ManufacturerBox.SelectedIndex = 0;
            }
            products = Core.Context.Products_.AsNoTracking()
                .Include(p => p.Manufacturers_).Include(p => p.Supplier).Include(p => p.Categories_)
                .OrderBy(p => p.Article).ToList();
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (products == null)
                return;

            List<Products_> rows = products;

            if (staff)
                rows = FilterProducts(rows);

            ShowProducts(rows);
        }

        /// <summary>Применяет поиск, фильтр по производителю и выбранную сортировку к одному списку товаров.</summary>
        /// <param name="rows">Товары, уже загруженные из базы.</param>
        /// <returns>Товары, которые нужно показать в каталоге.</returns>
        private List<Products_> FilterProducts(List<Products_> rows)
        {
            string search = SearchBox.Text.Trim().ToLower();

            foreach (string word in search.Split(' '))
            {
                if (word != "")
                    rows = rows.Where(p => SearchText(p).Contains(word)).ToList();
            }

            if (ManufacturerBox.SelectedIndex > 0)
            {
                string manufacturer = (string)ManufacturerBox.SelectedItem;
                rows = rows.Where(p => p.Manufacturers_?.ManufacturerName == manufacturer).ToList();
            }

            switch (SortBox.SelectedIndex)
            {
                case 1:
                    rows = rows.OrderBy(p => p.StockQuantity).ToList();
                    break;

                case 2:
                    rows = rows.OrderByDescending(p => p.StockQuantity).ToList();
                    break;

                case 3:
                    rows = rows.OrderBy(p => p.Price).ToList();
                    break;

                case 4:
                    rows = rows.OrderByDescending(p => p.Price).ToList();
                    break;

                case 5:
                    rows = rows.OrderBy(p => p.DiscountPercentage).ToList();
                    break;

                case 6:
                    rows = rows.OrderByDescending(p => p.DiscountPercentage).ToList();
                    break;
            }

            return rows;
        }

        private void ShowProducts(List<Products_> rows)
        {
            ProductsList.SelectedValuePath = "Product";

            ProductsList.ItemsSource = rows.Select(p => new
            {
                Product = p,
                p.ProductName,
                p.Description,
                p.MeasurementUnit,
                p.Price,
                p.StockQuantity,
                p.DiscountPercentage,
                CategoryName = p.Categories_?.CategoryName,
                ManufacturerName = p.Manufacturers_?.ManufacturerName,
                SupplierName = p.Supplier?.ManufacturerName,
                LargeDiscount = p.DiscountPercentage > 12,
                HasDiscount = p.DiscountPercentage > 0,
                FinalPrice = Math.Round((p.Price ?? 0) * (1 - (p.DiscountPercentage ?? 0) / 100.0), 2),
                ImagePath = LoadImage(p.Photo)
            }).ToList();
        }

        /// <summary>Собирает текстовые поля товара для поиска по нескольким словам.</summary>
        /// <param name="p">Товар из каталога.</param>
        /// <returns>Строка в нижнем регистре для поиска без учёта регистра.</returns>
        private string SearchText(Products_ p)
        {
            return string.Join(" ", p.Article, p.ProductName, p.Description, p.MeasurementUnit,
                p.Categories_?.CategoryName, p.Manufacturers_?.ManufacturerName,
                p.Supplier?.ManufacturerName, p.Photo).ToLower();
        }

        internal static string PhotoPath(string photo)
        {
            string name = Path.GetFileName(photo ?? "");
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", name);
            if (File.Exists(file))
                return file;
            if (name != "")
            {
                string path = "pack://application:,,,/images/" + Uri.EscapeDataString(name.ToLower());
                try
                {
                    var resource = Application.GetResourceStream(new Uri(path));
                    if (resource != null)
                    {
                        resource.Stream.Close();
                        return path;
                    }
                }
                catch (IOException)
                {
                    // Если ресурса нет, ниже возвращается заглушка.
                }
            }
            return "pack://application:,,,/images/picture.png";
        }

        private static BitmapImage LoadImage(string photo)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(PhotoPath(photo));
            image.EndInit();
            image.Freeze();
            return image;
        }

        private void FiltersChanged(object sender, RoutedEventArgs e) => ApplyFilters();
        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.Navigate(new LoginPage());
        private void Add_Click(object sender, RoutedEventArgs e) => Edit(null);
        private void Edit_Click(object sender, MouseButtonEventArgs e)
        {
            var item = ItemsControl.ContainerFromElement(ProductsList, e.OriginalSource as DependencyObject) as ListViewItem;
            if (item != null)
                Edit(ProductsList.SelectedValue as Products_);
        }

        private void Edit(Products_ product)
        {
            if (!admin)
                return;
            try
            {
                var window = new ProductEditWindow(product) { Owner = Window.GetWindow(this) };
                if (window.ShowDialog() == true)
                    LoadProducts();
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
            var p = ProductsList.SelectedValue as Products_;
            if (p == null)
            {
                MessageBox.Show("Выберите товар в каталоге.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                if (Core.Context.OrderProducts_.Any(i => i.ProductID == p.ID))
                    throw new InvalidOperationException("Товар входит в заказ. Удаление запрещено.");
                if (MessageBox.Show("Удалить товар «" + p.ProductName + "»?", "Удаление товара", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;
                var current = Core.Context.Products_.Find(p.ID);
                if (current == null)
                    throw new InvalidOperationException("Товар уже удалён.");
                Core.Context.Products_.Remove(current);
                Core.Context.SaveChanges();
                LoadProducts();
                ProductEditWindow.RemoveUnusedPhoto(p.Photo);
            }
            catch (Exception ex)
            {
                Core.Reset();
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            if (!staff)
                return;
            try { NavigationService.Navigate(new OrdersPage(displayName, admin)); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
