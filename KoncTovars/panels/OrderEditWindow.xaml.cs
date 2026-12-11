using KoncTovars.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace KoncTovars.panels
{
    public partial class OrderEditWindow : Window
    {
        public static bool IsOpen { get; private set; }

        private readonly long? _orderId;
        private readonly ObservableCollection<OrderItemRow> _rows = new();

        public OrderEditWindow(long? orderId)
        {
            InitializeComponent();

            _orderId = orderId;
            IsOpen = true;
            Closed += (sender, args) => IsOpen = false;

            ItemsList.ItemsSource = _rows;

            LoadDictionaries();

            if (orderId == null)
            {
                Title = "Добавление заказа — ООО «КанцМир»";
                ArticleBox.Text = "(назначается автоматически)";
                OrderDateBox.SelectedDate = DateTime.Today;
            }
            else
            {
                Title = "Редактирование заказа — ООО «КанцМир»";
                LoadOrder(orderId.Value);
            }
        }

        private void LoadDictionaries()
        {
            using var db = new AppDbContext();

            StatusBox.ItemsSource = db.OrderStatuses.OrderBy(s => s.Name).ToList();
            StatusBox.DisplayMemberPath = "Name";
            StatusBox.SelectedValuePath = "OrderStatusId";

            var points = db.PickupPoints
                .Include(p => p.CityStreet).ThenInclude(cs => cs.City)
                .Include(p => p.CityStreet).ThenInclude(cs => cs.Street)
                .OrderBy(p => p.PickupPointId)
                .ToList()
                .Select(p => new PickupPointItem
                {
                    Id = p.PickupPointId,
                    Address = $"{p.PostalIndex}, г. {p.CityStreet.City.Name}, ул. {p.CityStreet.Street.Name}, {p.House}"
                })
                .ToList();

            PickupPointBox.ItemsSource = points;
            PickupPointBox.DisplayMemberPath = "Address";
            PickupPointBox.SelectedValuePath = "Id";


            ProductBox.ItemsSource = db.Products.OrderBy(p => p.Name).ToList();
            ProductBox.DisplayMemberPath = "Name";
            ProductBox.SelectedValuePath = "ProductId";
        }

        private void LoadOrder(long orderId)
        {
            using var db = new AppDbContext();

            var order = db.CustomerOrders
                .Include(o => o.OrderItems).ThenInclude(i => i.Product)
                .First(o => o.OrderId == orderId);

            ArticleBox.Text = order.Article;
            StatusBox.SelectedValue = order.OrderStatusId;
            PickupPointBox.SelectedValue = order.PickupPointId;
            OrderDateBox.SelectedDate = order.OrderDate.ToDateTime(TimeOnly.MinValue);
            IssueDateBox.SelectedDate = order.IssueDate?.ToDateTime(TimeOnly.MinValue);

            _rows.Clear();

            foreach (var item in order.OrderItems)
            {
                _rows.Add(new OrderItemRow
                {
                    ProductId = item.ProductId,
                    Name = item.Product.Name,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                });
            }
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            if (ProductBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите товар для добавления в заказ.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(QuantityBox.Text.Trim(), out var quantity) || quantity <= 0)
            {
                MessageBox.Show("Количество должно быть целым числом больше нуля.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var product = (Product)ProductBox.SelectedItem;
            var existing = _rows.FirstOrDefault(r => r.ProductId == product.ProductId);

            if (existing != null)
            {
                existing.Quantity += quantity;
                ItemsList.Items.Refresh();
                return;
            }

            _rows.Add(new OrderItemRow
            {
                ProductId = product.ProductId,
                Name = product.Name,
                Quantity = quantity,
                UnitPrice = product.Price
            });
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (ItemsList.SelectedItem is OrderItemRow row)
            {
                _rows.Remove(row);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm())
            {
                return;
            }

            try
            {
                using var db = new AppDbContext();

                CustomerOrder order;
                var oldItems = new List<OrderItem>();

                if (_orderId == null)
                {
                    order = new CustomerOrder();
                    db.CustomerOrders.Add(order);
                }
                else
                {
                    order = db.CustomerOrders
                        .Include(o => o.OrderItems)
                        .First(o => o.OrderId == _orderId.Value);

                    oldItems = order.OrderItems.ToList();
                }

                order.OrderStatusId = (short)StatusBox.SelectedValue!;
                order.PickupPointId = (short)PickupPointBox.SelectedValue!;
                order.OrderDate = DateOnly.FromDateTime(OrderDateBox.SelectedDate!.Value);
                order.IssueDate = IssueDateBox.SelectedDate == null
                    ? null
                    : DateOnly.FromDateTime(IssueDateBox.SelectedDate.Value);

                foreach (var row in _rows)
                {
                    var item = oldItems.FirstOrDefault(i => i.ProductId == row.ProductId);

                    if (item == null)
                    {
                        order.OrderItems.Add(new OrderItem
                        {
                            ProductId = row.ProductId,
                            Quantity = row.Quantity,
                            UnitPrice = row.UnitPrice
                        });
                    }
                    else
                    {
                        item.Quantity = row.Quantity;
                        item.UnitPrice = row.UnitPrice;
                        oldItems.Remove(item);
                    }
                }

                foreach (var leftover in oldItems)
                {
                    db.OrderItems.Remove(leftover);
                }

                db.SaveChanges();

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                var details = ex.InnerException?.Message ?? ex.Message;

                MessageBox.Show($"Не удалось сохранить заказ: {details}",
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateForm()
        {
            if (StatusBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите статус заказа.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (PickupPointBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите адрес пункта выдачи.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (OrderDateBox.SelectedDate == null)
            {
                MessageBox.Show("Укажите дату заказа.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (IssueDateBox.SelectedDate != null &&
                IssueDateBox.SelectedDate < OrderDateBox.SelectedDate)
            {
                MessageBox.Show("Дата выдачи не может быть раньше даты заказа.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (_rows.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одну позицию в заказ.", "Ошибка ввода",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class PickupPointItem
    {
        public short Id { get; set; }

        public string Address { get; set; } = "";
    }

    public class OrderItemRow
    {
        public long ProductId { get; set; }

        public string Name { get; set; } = "";

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public string Text =>
            $"{Name} × {Quantity} = {Math.Round(Quantity * UnitPrice, 2):N2} ₽";
    }
}