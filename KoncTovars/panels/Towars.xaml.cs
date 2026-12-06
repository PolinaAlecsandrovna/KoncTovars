using KoncTovars.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace KoncTovars.panels
{
    
    public partial class Towars : Window
    {
        private readonly AppUser? _user;

        public Towars(AppUser? user)
        {
            InitializeComponent();

            _user = user;
            UserText.Text = user?.FullName ?? "Гость";

            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                using var db = new AppDbContext();

                var products = db.Products
                    .Include(p => p.Category)
                    .Include(p => p.Manufacturer)
                    .Include(p => p.Supplier)
                    .Include(p => p.Unit)
                    .OrderBy(p => p.Name)
                    .ToList();

                var cards = new List<ProductCard>();

                foreach (var product in products)
                {
                    cards.Add(new ProductCard
                    {
                        Id = product.ProductId,
                        Name = product.Name,
                        Category = product.Category.Name,
                        Description = product.Description ?? "",
                        Manufacturer = product.Manufacturer.Name,
                        Supplier = product.Supplier.Name,
                        Price = product.Price,
                        Unit = product.Unit.ShortName,
                        Stock = product.StockQuantity,
                        DiscountPercent = product.DiscountPercent,
                        ImagePath = product.ImagePath
                    });
                }

                Towars_ListBox.ItemsSource = cards;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить товары: {ex.Message}",
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            new Login().Show();
            Close();
        }
    }

    public class ProductCard
    {
        public long Id { get; set; }

        public string Name { get; set; } = "";

        public string Category { get; set; } = "";

        public string Description { get; set; } = "";

        public string Manufacturer { get; set; } = "";

        public string Supplier { get; set; } = "";

        public decimal Price { get; set; }

        public string Unit { get; set; } = "";

        public int Stock { get; set; }

        public decimal DiscountPercent { get; set; }

        public string? ImagePath { get; set; }

   
        public string ImageFile =>
            string.IsNullOrWhiteSpace(ImagePath)
                ? "pack://application:,,,/image/picture.png"
                : $"pack://application:,,,/image/{ImagePath}";

        public decimal FinalPrice => Math.Round(Price * (1 - DiscountPercent / 100m), 2);

        public bool HasDiscount => DiscountPercent > 0;

        public bool HasBigDiscount => DiscountPercent > 15;

        public bool IsOutOfStock => Stock == 0;
    }
}