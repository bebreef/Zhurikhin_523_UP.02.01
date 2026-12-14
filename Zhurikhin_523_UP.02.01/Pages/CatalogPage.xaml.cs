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
        private List<Products> products;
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
            products = Core.Context.Products.AsNoTracking()
                .Include(p => p.Manufacturers).Include(p => p.Suppliers).Include(p => p.ProductCategories)
                .OrderBy(p => p.ID).ToList();
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (products == null)
                return;

            List<Products> rows = products;

            if (staff)
                rows = FilterProducts(rows);

            ShowProducts(rows);
        }

        /// <summary>Применяет поиск, диапазон скидки и выбранную сортировку к одному списку товаров.</summary>
        /// <param name="rows">Товары, уже загруженные из базы.</param>
        /// <returns>Товары, которые нужно показать в каталоге.</returns>
        private List<Products> FilterProducts(List<Products> rows)
        {
            var words = SearchBox.Text.Split(
                new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            rows = rows.Where(p => words.All(word =>
                new[]
                {
            p.ID,
            p.ProductName,
            p.ProductCategories.CategoryName,
            p.Manufacturers.ManufacturerName,
            p.Suppliers.SupplierName,
            p.Description,
            p.MeasurmentUnit,
            p.Photo
                }
                .Any(value => value != null &&
                    value.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)))
                .ToList();

            switch (RangeBox.SelectedIndex)
            {
                case 1:
                    rows = rows.Where(p => p.DiscountPercentage < 12).ToList();
                    break;

                case 2:
                    rows = rows.Where(p => p.DiscountPercentage >= 12 &&
                                           p.DiscountPercentage < 19).ToList();
                    break;

                case 3:
                    rows = rows.Where(p => p.DiscountPercentage >= 19).ToList();
                    break;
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

        private void ShowProducts(List<Products> rows)
        {
            ProductsList.SelectedValuePath = "Product";

            ProductsList.ItemsSource = rows.Select(p => new
            {
                Product = p,
                p.ProductName,
                p.Description,
                p.MeasurmentUnit,
                p.Price,
                p.StockQuantity,
                p.DiscountPercentage,
                p.ProductCategories.CategoryName,
                p.Manufacturers.ManufacturerName,
                p.Suppliers.SupplierName,

                LargeDiscount = p.DiscountPercentage > 15,
                HasDiscount = p.DiscountPercentage > 0,

                FinalPrice = Math.Round(
                    p.Price * (1m - p.DiscountPercentage / 100m), 2),

                ImagePath = LoadImage(p.Photo)

            }).ToList();
        }

        internal static string PhotoPath(string photo)
        {
            string name = Path.GetFileName(photo ?? "");
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", name);
            if (File.Exists(file))
                return file;
            string resource = "pack://application:,,,/images/" + Uri.EscapeDataString(name.ToLowerInvariant());
            if (name.Length > 0)
            {
                System.Windows.Resources.StreamResourceInfo image = null;
                try { image = Application.GetResourceStream(new Uri(resource)); }
                catch (IOException) {}
                if (image != null)
                {
                    image.Stream.Dispose();
                    return resource;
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
                Edit(ProductsList.SelectedValue as Products);
        }

        private void Edit(Products product)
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
            var p = ProductsList.SelectedValue as Products;
            if (p == null)
            {
                MessageBox.Show("Выберите товар в каталоге.", "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                if (Core.Context.OrderItems.Any(i => i.ItemID == p.ID))
                    throw new InvalidOperationException("Товар входит в заказ. Удаление запрещено.");
                if (MessageBox.Show("Удалить товар «" + p.ProductName + "»?", "Удаление товара", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;
                var current = Core.Context.Products.Find(p.ID);
                if (current == null)
                    throw new InvalidOperationException("Товар уже удалён.");
                Core.Context.Products.Remove(current);
                try { Core.Context.SaveChanges(); }
                catch { Core.Context.Entry(current).State = EntityState.Detached; throw; }
                LoadProducts();
                ProductEditWindow.RemoveUnusedPhoto(p.Photo);
            }
            catch (Exception ex)
            {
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
