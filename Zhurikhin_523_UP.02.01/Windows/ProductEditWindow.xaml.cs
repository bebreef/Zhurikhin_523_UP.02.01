using Microsoft.Win32;
using System;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Data;
using System.Data.Entity;
using System.Windows;
using System.Windows.Media.Imaging;
using Zhurikhin_523_UP._02._01.Pages;

namespace Zhurikhin_523_UP._02._01.Windows
{
    /// <summary>Форма товара, изменения попадают в БД только при сохранении</summary>
    public partial class ProductEditWindow : Window
    {
        private readonly Products original;
        private string selectedFile;

        public ProductEditWindow(Products product)
        {
            InitializeComponent();
            original = product;
            Title = product == null ? "Добавить товар" : "Редактировать товар";
            CategoryBox.ItemsSource = Core.Context.ProductCategories.OrderBy(c => c.CategoryName).ToList();
            ManufacturerBox.ItemsSource = Core.Context.Manufacturers.OrderBy(m => m.ManufacturerName).ToList();
            SupplierBox.ItemsSource = Core.Context.Suppliers.OrderBy(s => s.SupplierName).ToList();
            IdPanel.Visibility = product == null ? Visibility.Collapsed : Visibility.Visible;
            ShowPhoto(CatalogPage.PhotoPath(product?.Photo));
            if (product == null)
                return;
            IdBox.Text = product.ID;
            NameBox.Text = product.ProductName;
            DescriptionBox.Text = product.Description;
            CategoryBox.SelectedValue = product.ProductCategoriesID;
            SupplierBox.SelectedValue = product.SupplierID;
            ManufacturerBox.SelectedValue = product.ManufacturerID;
            PriceBox.Text = product.Price.ToString("0.00");
            StockBox.Text = product.StockQuantity.ToString();
            DiscountBox.Text = product.DiscountPercentage.ToString();
            UnitBox.Text = product.MeasurmentUnit;
        }

        private void ShowPhoto(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            Preview.Source = image;
        }

        private void Photo_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp" };
            if (dialog.ShowDialog(this) != true)
                return;
            try
            {
                ShowPhoto(dialog.FileName);
                selectedFile = dialog.FileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Products ReadForm()
        {
            decimal price;
            int stock, discount;
            string amount = PriceBox.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price)
                || price < 0 || decimal.Round(price, 2) != price || price > 9999999999999999.99m)
                throw new ArgumentException("Введите цену от нуля, с точностью до копейки.");
            if (!int.TryParse(StockBox.Text, out stock) || stock < 0)
                throw new ArgumentException("Введите целый неотрицательный остаток.");
            if (!int.TryParse(DiscountBox.Text, out discount) || discount < 0 || discount > 100)
                throw new ArgumentException("Введите целую скидку от 0 до 100%.");
            if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(UnitBox.Text)
                || string.IsNullOrWhiteSpace(DescriptionBox.Text))
                throw new ArgumentException("Заполните название, единицу измерения и описание.");
            if (CategoryBox.SelectedValue == null || ManufacturerBox.SelectedValue == null || SupplierBox.SelectedValue == null)
                throw new ArgumentException("Выберите категорию, производителя и поставщика.");
            return new Products
            {
                ID = original?.ID, Photo = original?.Photo, ProductName = NameBox.Text.Trim(),
                Description = DescriptionBox.Text.Trim(), MeasurmentUnit = UnitBox.Text.Trim(),
                ProductCategoriesID = (int)CategoryBox.SelectedValue, ManufacturerID = (int)ManufacturerBox.SelectedValue,
                SupplierID = (int)SupplierBox.SelectedValue, Price = price, StockQuantity = stock, DiscountPercentage = discount
            };
        }

        /// <summary>Копирует выбранное фото в папку приложения. Уменьшает большие фото до 300 × 200 пикселей с сохранением пропорций.</summary>
        /// <param name="source">Путь к файлу, выбранному в диалоге.</param>
        /// <returns>Имя копии, которое записывается в поле Photo товара.</returns>
        internal static string CopyPhoto(string source)
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
            Directory.CreateDirectory(folder);
            var image = new BitmapImage();
            using (var stream = File.OpenRead(source))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
            }
            double scale = Math.Min(1, Math.Min(300.0 / image.PixelWidth, 200.0 / image.PixelHeight));
            var encoder = new PngBitmapEncoder();
            var scaled = new TransformedBitmap(image, new System.Windows.Media.ScaleTransform(scale, scale));
            encoder.Frames.Add(BitmapFrame.Create(scaled));
            string name = Guid.NewGuid().ToString("N") + ".png";
            using (var output = File.Create(Path.Combine(folder, name)))
                encoder.Save(output);
            return name;
        }

        internal static void RemoveUnusedPhoto(string photo)
        {
            Guid generated;
            if (string.IsNullOrEmpty(photo) || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(photo), "N", out generated))
                return;
            if (!Core.Context.Products.Any(p => p.Photo == photo))
                File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", Path.GetFileName(photo)));
        }

        /// <summary>Назначает номер новому товару и сохраняет заполненные поля через EF</summary>
        private void SaveProduct(Products product)
        {
            var db = Core.Context;
            using (var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                Products tracked = null;
                try
                {
                    if (original == null)
                    {
                        long maximum = 0;
                        foreach (string id in db.Products.Select(p => p.ID))
                        {
                            long number;
                            if (long.TryParse(id, out number) && number > maximum)
                                maximum = number;
                        }
                        product.ID = checked(maximum + 1).ToString();
                        tracked = db.Products.Add(product);
                    }
                    else
                    {
                        tracked = db.Products.Find(original.ID);
                        if (tracked == null)
                            throw new InvalidOperationException("Товар уже удалён.");
                        db.Entry(tracked).CurrentValues.SetValues(product);
                    }
                    db.SaveChanges();
                    transaction.Commit();
                }
                finally
                {
                    if (tracked != null)
                        db.Entry(tracked).State = EntityState.Detached;
                }
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string pendingPhoto = null;
            try
            {
                var product = ReadForm();
                if (selectedFile != null)
                {
                    pendingPhoto = CopyPhoto(selectedFile);
                    product.Photo = pendingPhoto;
                }
                SaveProduct(product);
                pendingPhoto = null;
                DialogResult = true;
                if (selectedFile != null)
                    RemoveUnusedPhoto(original?.Photo);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                if (pendingPhoto != null)
                    System.IO.File.Delete(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images", pendingPhoto));
            }
        }
    }
}
