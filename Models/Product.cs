using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace VeloDrive.Models
{
    public class Product
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public int ManufacturerId { get; set; }
        public string ManufacturerName { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public int UnitId { get; set; }
        public string UnitName { get; set; }
        public decimal Price { get; set; }
        public decimal Discount { get; set; }
        public int StockQuantity { get; set; }
        public string Photo { get; set; }


        public string Title
        {
            get { return CategoryName + " | " + ProductName; }
        }

        public bool HasDiscount
        {
            get { return Discount > 0; }
        }

        public decimal FinalPrice
        {
            get { return Math.Round(Price * (100 - Discount) / 100, 2); }
        }

        public string OldPriceText
        {
            get { return Price.ToString("F2"); }
        }

        public string FinalPriceText
        {
            get { return FinalPrice.ToString("F2"); }
        }

        public string DiscountText
        {
            get { return Discount.ToString("0.##") + "%"; }
        }

        public Visibility OldPriceVisibility
        {
            get { return HasDiscount ? Visibility.Visible : Visibility.Collapsed; }
        }

        public Brush RowBackground
        {
            get
            {
                if (StockQuantity == 0)
                {
                    return Brushes.LightGray;
                }

                if (Discount > 15)
                {
                    return (Brush)new BrushConverter().ConvertFromString("#483D8B");
                }

                return Brushes.White;
            }
        }

        public BitmapImage PhotoImage
        {
            get { return ImageHelper.LoadImage(Photo); }
        }
    }
}
