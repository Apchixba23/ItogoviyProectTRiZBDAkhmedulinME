using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BookWorldTerminal
{
    public class User
    {
        public int UserID { get; set; }
        public int RoleID { get; set; }
        public string RoleName { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Login { get; set; } = "";
    }

    public class Product
    {
        public string Article { get; set; } = "";
        public string ProductName { get; set; } = "";
        public string Unit { get; set; } = "шт.";
        public decimal Price { get; set; }
        public string Author { get; set; } = "";
        public int ManufacturerID { get; set; }
        public string ManufacturerName { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public int Discount { get; set; }
        public int StockQuantity { get; set; }
        public string Description { get; set; } = "";
        public string Photo { get; set; } = "";

        public decimal FinalPrice => Math.Round(Price * (100 - Discount) / 100m, 2);
        public bool HasDiscount => Discount > 0;
        public string OldPriceText => HasDiscount ? $"{Price:N2} ₽" : "";
        public string FinalPriceText => $"{FinalPrice:N2} ₽";
        public string DiscountText => HasDiscount ? $"-{Discount}%" : "";
        public string StockText => StockQuantity > 0 ? $"В наличии: {StockQuantity} {Unit}" : "Нет в наличии";

        public Brush CardBackground => Discount > 15
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E8B57"))
            : Brushes.White;

        public Brush CardTextColor => Discount > 15 ? Brushes.White : Brushes.Black;
        public Brush StockColor => StockQuantity == 0 ? Brushes.LightSkyBlue : CardTextColor;

        public ImageSource ProductImage
        {
            get
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string path = !string.IsNullOrWhiteSpace(Photo)
                    ? Path.Combine(baseDir, "Resources", Photo)
                    : "";

                if (!File.Exists(path))
                    path = Path.Combine(baseDir, "Resources", "picture.png");

                if (File.Exists(path))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(path, UriKind.Absolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    return bmp;
                }
                return null!;
            }
        }
    }

    public class CartItem
    {
        public Product Product { get; set; } = null!;
        public int Quantity { get; set; }
        public decimal TotalPrice => Product.FinalPrice * Quantity;
        public decimal TotalDiscount => (Product.Price - Product.FinalPrice) * Quantity;
        public string LineText => $"{Product.ProductName} — {Quantity} шт. × {Product.FinalPrice:N2} ₽ = {TotalPrice:N2} ₽";
    }

    public class OrderView
    {
        public int OrderID { get; set; }
        public DateTime OrderDate { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public string ClientName { get; set; } = "Гость";
        public int PickupCode { get; set; }
        public int StatusID { get; set; }
        public string StatusName { get; set; } = "";
        public string ItemsSummary { get; set; } = "";
        public string OrderDateText => OrderDate.ToString("dd.MM.yyyy");
        public string DeliveryDateText => DeliveryDate?.ToString("dd.MM.yyyy") ?? "Не назначена";
    }
}
