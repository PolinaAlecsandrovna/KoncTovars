using KoncTovars.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace KoncTovars.panels
{
public partial class ProductEditWindow : Window
    {
        public static bool IsOpen { get; private set; }

        private readonly long? _productId;
        private string? _photoPath;

        public ProductEditWindow(long? productId)
        {
            InitializeComponent();

            _productId = productId;
            IsOpen = true;
            Closed += (sender, args) => IsOpen = false;

            LoadDictionaries();

            if (productId == null)
            {
                Title = "Добавление товара — ООО «КанцМир»";
                PhotoImage.Source = ProductCard.LoadImage(null);
            }
            else
            {
                Title = "Редактирование товара — ООО «КанцМир»";
                IdBox.Text = productId.Value.ToString();
                LoadProduct(productId.Value);
            }
        }

        private void LoadDictionaries()
        {
            using var db = new AppDbContext();

            CategoryBox.ItemsSource = db.Categories.OrderBy(c => c.Name).ToList();
            CategoryBox.DisplayMemberPath = "Name";
            CategoryBox.SelectedValuePath = "CategoryId";

            ManufacturerBox.ItemsSource = db.Manufacturers.OrderBy(m => m.Name).ToList();
            ManufacturerBox.DisplayMemberPath = "Name";
            ManufacturerBox.SelectedValuePath = "ManufacturerId";

            SupplierBox.ItemsSource = db.Suppliers.OrderBy(s => s.Name).ToList();
            SupplierBox.DisplayMemberPath = "Name";
            SupplierBox.SelectedValuePath = "SupplierId";

            UnitBox.ItemsSource = db.Units.OrderBy(u => u.Name).ToList();
            UnitBox.DisplayMemberPath = "Name";
            UnitBox.SelectedValuePath = "UnitId";
        }

        private void LoadProduct(long productId)
        {
            using var db = new AppDbContext();

            var product = db.Products
                .Include(p => p.Supplier)
                .First(p => p.ProductId == productId);

            NameBox.Text = product.Name;
            CategoryBox.SelectedValue = product.CategoryId;
            DescriptionBox.Text = product.Description;
            ManufacturerBox.SelectedValue = product.ManufacturerId;
            SupplierBox.SelectedValue = product.SupplierId;
            PriceBox.Text = product.Price.ToString("0.##");
            UnitBox.SelectedValue = product.UnitId;
            StockBox.Text = product.StockQuantity.ToString();
            DiscountBox.Text = product.DiscountPercent.ToString("0.##");

            _photoPath = product.ImagePath;
            PhotoImage.Source = ProductCard.LoadImage(_photoPath);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm(out var price, out var stock, out var discount))
            {
                return;
            }

            try
            {
                using var db = new AppDbContext();

                Product product;

                if (_productId == null)
                {
                    product = new Product();
                    product.Article = NewArticle(db);
                    product.CreatedAt = DateTime.UtcNow;
                    db.Products.Add(product);
                }
                else
                {
                    product = db.Products.Find(_productId.Value)!;
                }

                product.Name = NameBox.Text.Trim();
                product.CategoryId = (short)CategoryBox.SelectedValue!;
                product.Description = DescriptionBox.Text.Trim();
                product.ManufacturerId = (short)ManufacturerBox.SelectedValue!;
                product.SupplierId = (short)SupplierBox.SelectedValue!;
                product.Price = price;
                product.UnitId = (short)UnitBox.SelectedValue!;
                product.StockQuantity = stock;
                product.DiscountPercent = discount;
                product.ImagePath = _photoPath;
                product.UpdatedAt = DateTime.UtcNow;

                db.SaveChanges();

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                var details = ex.InnerException?.Message ?? ex.Message;

                MessageBox.Show($"Не удалось сохранить товар: {details}",
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string NewArticle(AppDbContext db)
        {
            var number = db.Products.Count() + 1;

            while (db.Products.Any(p => p.Article == "KM" + number.ToString("D4")))
            {
                number++;
            }

            return "KM" + number.ToString("D4");
        }

        private bool ValidateForm(out decimal price, out int stock, out decimal discount)
        {
            price = 0;
            stock = 0;
            discount = 0;


            if (NameBox.Text.Trim().Length == 0)
            {
                MessageBox.Show("Укажите наименование товара.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (CategoryBox.SelectedValue == null ||
                ManufacturerBox.SelectedValue == null ||
                SupplierBox.SelectedValue == null ||
                UnitBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите категорию, производителя, поставщика и единицу измерения.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            var priceText = PriceBox.Text.Trim().Replace(',', '.');

            if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price) ||
                price < 0)
            {
                MessageBox.Show("Цена должна быть числом не меньше нуля. Дробная часть отделяется запятой или точкой.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!int.TryParse(StockBox.Text.Trim(), out stock) || stock < 0)
            {
                MessageBox.Show("Количество на складе должно быть целым числом не меньше нуля.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            var discountText = DiscountBox.Text.Trim().Replace(',', '.');

            if (!decimal.TryParse(discountText, NumberStyles.Number, CultureInfo.InvariantCulture, out discount) ||
                discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть числом от 0 до 100.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                var folder = Path.Combine(AppContext.BaseDirectory, "images");
                Directory.CreateDirectory(folder);

                var fileName = Guid.NewGuid().ToString("N") + ".jpg";
                var target = Path.Combine(folder, fileName);

                SaveResizedImage(dialog.FileName, target);

                DeleteOldPhoto();

                _photoPath = Path.Combine("images", fileName);
                PhotoImage.Source = ProductCard.LoadImage(_photoPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить изображение: {ex.Message}",
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void SaveResizedImage(string sourcePath, string targetPath)
        {
            var image = new BitmapImage(new Uri(sourcePath));

            var scale = Math.Min(1.0, Math.Min(300.0 / image.PixelWidth, 200 / image.PixelHeight));

            var resized = new TransformedBitmap(image, new System.Windows.Media.ScaleTransform(scale, scale));
            var encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(resized));

            using var stream = File.Create(targetPath);
            encoder.Save(stream);
        }

        private void DeleteOldPhoto()
        {
            if (string.IsNullOrWhiteSpace(_photoPath) || !_photoPath.StartsWith("images"))
            {
                return;
            }

            var oldFile = Path.Combine(AppContext.BaseDirectory, _photoPath);

            if (File.Exists(oldFile))
            {
                File.Delete(oldFile);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}