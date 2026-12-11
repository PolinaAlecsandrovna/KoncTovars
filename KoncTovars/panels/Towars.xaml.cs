using KoncTovars.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KoncTovars.panels
{
    public partial class Towars : Window
    {
        private readonly AppUser? _user;
        private readonly bool _isAdmin;
        private readonly bool _canFilter;
        private List<ProductCard> _all = new();

        public Towars(AppUser? user)
        {
            InitializeComponent();

            _user = user;

            var role = user?.Role?.Code;
            _isAdmin = role == "admin";
            _canFilter = role == "admin" || role == "manager";

            UserText.Text = user?.FullName ?? "Гость";

            FilterPanel.Visibility = _canFilter ? Visibility.Visible : Visibility.Collapsed;

            var adminVisibility = _isAdmin ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = adminVisibility;
            DeleteButton.Visibility = adminVisibility;

            OrdersButton.Visibility = _canFilter ? Visibility.Visible : Visibility.Collapsed;

            SortBox.ItemsSource = new[]
            {
                "Без сортировки",
                "Количество ↑", "Количество ↓",
                "Цена ↑", "Цена ↓",
                "Скидка ↑", "Скидка ↓"
            };
            SortBox.SelectedIndex = 0;

            LoadManufacturers();
            LoadProducts();
        }

        private void LoadManufacturers()
        {
            using var db = new AppDbContext();

            var names = new List<string> { "Все производители" };
            names.AddRange(db.Manufacturers.OrderBy(m => m.Name).Select(m => m.Name).ToList());

            ManufacturerBox.ItemsSource = names;
            ManufacturerBox.SelectedIndex = 0;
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

                _all = new List<ProductCard>();

                foreach (var product in products)
                {
                    _all.Add(new ProductCard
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

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить товары: {ex.Message}",
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Filters_Changed(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            IEnumerable<ProductCard> result = _all;

            if (_canFilter && _all.Count > 0)
            {
                var search = SearchBox.Text.Trim();

                if (search.Length > 0)
                {
                    result = result.Where(p => SearchText(p).Contains(search, StringComparison.OrdinalIgnoreCase));
                }

                if (ManufacturerBox.SelectedIndex > 0)
                {
                    var manufacturer = (string)ManufacturerBox.SelectedItem;
                    result = result.Where(p => p.Manufacturer == manufacturer);
                }

                result = SortBox.SelectedIndex switch
                {
                    1 => result.OrderBy(p => p.Stock),
                    2 => result.OrderByDescending(p => p.Stock),
                    3 => result.OrderBy(p => p.Price),
                    4 => result.OrderByDescending(p => p.Price),
                    5 => result.OrderBy(p => p.DiscountPercent),
                    6 => result.OrderByDescending(p => p.DiscountPercent),
                    _ => result
                };
            }

            Towars_ListBox.ItemsSource = result.ToList();
        }

        private static string SearchText(ProductCard card)
        {
            return card.Name + " " + card.Description + " " + card.Category + " " +
                   card.Manufacturer + " " + card.Supplier + " " + card.Unit;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin)
            {
                return;
            }

            if (ProductEditWindow.IsOpen)
            {
                MessageBox.Show("Окно редактирования уже открыто. Закройте его перед открытием нового.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var window = new ProductEditWindow(null) { Owner = this };

            if (window.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void Card_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_isAdmin)
            {
                return;
            }

            if (e.ClickCount != 2)
            {
                return;
            }

            if (ProductEditWindow.IsOpen)
            {
                MessageBox.Show("Окно редактирования уже открыто. Закройте его перед открытием нового.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (sender is FrameworkElement element && element.DataContext is ProductCard card)
            {
                var window = new ProductEditWindow(card.Id) { Owner = this };

                if (window.ShowDialog() == true)
                {
                    LoadProducts();
                }
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin)
            {
                return;
            }

            if (Towars_ListBox.SelectedItem is not ProductCard card)
            {
                MessageBox.Show("Выберите товар в списке.", "Удаление товара",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var answer = MessageBox.Show($"Удалить товар «{card.Name}»? Действие нельзя отменить.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using var db = new AppDbContext();

                if (db.OrderItems.Any(i => i.ProductId == card.Id))
                {
                    MessageBox.Show("Товар присутствует в заказе и не может быть удалён. " +
                                    "Сначала удалите его из состава заказов.",
                        "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var product = db.Products.Find(card.Id);

                if (product != null)
                {
                    db.Products.Remove(product);
                    db.SaveChanges();
                }

                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить товар: {ex.Message}",
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            new OrdersWindow(_user).Show();
            Close();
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

        public ImageSource ImageFile => LoadImage(ImagePath);

        public decimal FinalPrice => Math.Round(Price * (1 - DiscountPercent / 100m), 2);

        public bool HasDiscount => DiscountPercent > 0;

        public bool HasBigDiscount => DiscountPercent > 15;

        public bool IsOutOfStock => Stock == 0;

        public static ImageSource LoadImage(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return new BitmapImage(new Uri("pack://application:,,,/image/picture.png"));
            }

            var file = Path.Combine(AppContext.BaseDirectory, path);

            if (File.Exists(file))
            {
                return new BitmapImage(new Uri(file));
            }

            return new BitmapImage(new Uri($"pack://application:,,,/image/{path}"));
        }
    }
}