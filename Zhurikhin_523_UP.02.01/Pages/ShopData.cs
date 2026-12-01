using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Zhurikhin_523_UP._02._01.Pages
{
    /// <summary>Регистрирует SQL Server для существующей EDMX-модели с подключением Entities.</summary>
    public sealed class ShopConfiguration : System.Data.Entity.DbConfiguration
    {
        public ShopConfiguration()
        {
            SetProviderServices("System.Data.SqlClient", System.Data.Entity.SqlServer.SqlProviderServices.Instance);
        }
    }

    /// <summary>Карточка товара с ценой, справочниками и путём к фотографии.</summary>
    public sealed class ProductCard
    {
        public string ID { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string ManufacturerName { get; set; }
        public string SupplierName { get; set; }
        public string MeasurmentUnit { get; set; }
        public string Description { get; set; }
        public string Photo { get; set; }
        public int ProductCategoriesID { get; set; }
        public int SupplierID { get; set; }
        public int ManufacturerID { get; set; }
        public decimal Price { get; set; }
        public int DiscountPercentage { get; set; }
        public int StockQuantity { get; set; }
        public bool LargeDiscount => DiscountPercentage > 15;
        public bool HasDiscount => DiscountPercentage > 0;
        public decimal FinalPrice => Math.Round(Price * (1m - DiscountPercentage / 100m), 2);
        public BitmapImage ImagePath
        {
            get
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(ShopData.PhotoPath(Photo));
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        public bool Matches(string word)
        {
            string[] fields = { ID, ProductName, CategoryName, SupplierName, ManufacturerName, MeasurmentUnit, Description, Photo };
            return fields.Any(value => value != null && value.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
        }
    }

    /// <summary>Читает карточки и сохраняет товары через соединение существующего Core.Context.</summary>
    internal static class ShopData
    {
        internal static List<ProductCard> Products()
        {
            // Явная проекция позволяет читать копейки даже со старой EDMX-моделью, где Price имеет тип int.
            return Core.Context.Database.SqlQuery<ProductCard>(@"SELECT p.ID, p.ProductName, p.MeasurmentUnit,
                CAST(p.Price AS decimal(18,2)) AS Price, p.SupplierID, p.ManufacturerID, p.ProductCategoriesID,
                p.DiscountPercentage, p.StockQuantity, p.Description, p.Photo, c.CategoryName,
                m.ManufacturerName, s.SupplierName FROM dbo.Products p
                JOIN dbo.ProductCategories c ON c.ID=p.ProductCategoriesID
                JOIN dbo.Manufacturers m ON m.ID=p.ManufacturerID
                JOIN dbo.Suppliers s ON s.ID=p.SupplierID ORDER BY p.ID").ToList();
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
                catch (IOException) { /* Ссылка из базы может указывать на отсутствующий ресурс. */ }
                if (image != null)
                {
                    image.Stream.Dispose();
                    return resource;
                }
            }
            return "pack://application:,,,/images/picture.png";
        }

        /// <summary>Сохраняет отдельную копию фото с ограничением 300 × 200 и сохранением пропорций.</summary>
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

        internal static void Save(ProductCard p, bool isNew)
        {
            var db = Core.Context.Database;
            using (var transaction = db.BeginTransaction(IsolationLevel.Serializable))
            {
                if (p.Price != decimal.Truncate(p.Price) && db.SqlQuery<int>(
                    "SELECT CAST(COLUMNPROPERTY(OBJECT_ID('dbo.Products'),'Price','Scale') AS int)").Single() < 2)
                    throw new InvalidOperationException("Для цены с копейками выполните db/PriceDecimal.sql.");
                string sql;
                if (isNew)
                {
                    // Исторические артикулы буквенно-цифровые. Новые номера образуют числовую последовательность.
                    p.ID = db.SqlQuery<long>(@"SELECT COALESCE(MAX(TRY_CONVERT(bigint,ID)), CONVERT(bigint,0))+1
                        FROM dbo.Products WITH (UPDLOCK,HOLDLOCK)").Single().ToString();
                    sql = @"INSERT dbo.Products (ID,ProductName,MeasurmentUnit,Price,SupplierID,ManufacturerID,
                        ProductCategoriesID,DiscountPercentage,StockQuantity,Description,Photo)
                        VALUES (@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p9,@p10)";
                }
                else
                    sql = @"UPDATE dbo.Products SET ProductName=@p1,MeasurmentUnit=@p2,Price=@p3,
                        SupplierID=@p4,ManufacturerID=@p5,ProductCategoriesID=@p6,DiscountPercentage=@p7,
                        StockQuantity=@p8,Description=@p9,Photo=@p10 WHERE ID=@p0";
                int rows = db.ExecuteSqlCommand(sql, p.ID, p.ProductName, p.MeasurmentUnit, p.Price, p.SupplierID,
                    p.ManufacturerID, p.ProductCategoriesID, p.DiscountPercentage, p.StockQuantity, p.Description,
                    (object)p.Photo ?? DBNull.Value);
                if (rows != 1)
                    throw new InvalidOperationException("Товар уже удалён. Обновите каталог.");
                transaction.Commit();
            }
        }

        internal static void Error(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(ex.GetBaseException().Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

