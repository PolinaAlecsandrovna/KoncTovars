using KoncTovars.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace KoncTovars.panels
{
    public partial class OrdersWindow : Window
    {
        private readonly AppUser? _user;
        private readonly bool _isAdmin;

        public OrdersWindow(AppUser? user)
        {
            InitializeComponent();

            _user = user;
            _isAdmin = user?.Role?.Code == "admin";

            UserText.Text = user?.FullName ?? "Гость";

            var adminVisibility = _isAdmin ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = adminVisibility;
            DeleteButton.Visibility = adminVisibility;

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                using var db = new AppDbContext();

                var orders = db.CustomerOrders
                    .Include(o => o.OrderStatus)
                    .Include(o => o.OrderItems)
                    .Include(o => o.PickupPoint).ThenInclude(p => p.CityStreet).ThenInclude(cs => cs.City)
                    .Include(o => o.PickupPoint).ThenInclude(p => p.CityStreet).ThenInclude(cs => cs.Street)
                    .OrderBy(o => o.OrderId)
                    .ToList();

                var cards = new List<OrderCard>();

                foreach (var order in orders)
                {
                    var point = order.PickupPoint;

                    cards.Add(new OrderCard
                    {
                        Id = order.OrderId,
                        Article = order.Article,
                        Status = order.OrderStatus.Name,
                        PickupPoint = $"{point.PostalIndex}, г. {point.CityStreet.City.Name}, ул. {point.CityStreet.Street.Name}, {point.House}",
                        OrderDate = order.OrderDate,
                        IssueDate = order.IssueDate
                    });
                }

                OrdersList.ItemsSource = cards;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить заказы: {ex.Message}",
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin)
            {
                return;
            }

            if (OrderEditWindow.IsOpen)
            {
                MessageBox.Show("Окно заказа уже открыто. Закройте его перед открытием нового.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var window = new OrderEditWindow(null) { Owner = this };

            if (window.ShowDialog() == true)
            {
                LoadOrders();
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

            if (OrderEditWindow.IsOpen)
            {
                MessageBox.Show("Окно заказа уже открыто. Закройте его перед открытием нового.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (sender is FrameworkElement element && element.DataContext is OrderCard card)
            {
                var window = new OrderEditWindow(card.Id) { Owner = this };

                if (window.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin)
            {
                return;
            }

            if (OrdersList.SelectedItem is not OrderCard card)
            {
                MessageBox.Show("Выберите заказ в списке.", "Удаление заказа",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var answer = MessageBox.Show($"Удалить заказ {card.Article}? Действие нельзя отменить.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using var db = new AppDbContext();

                var order = db.CustomerOrders.Find(card.Id);

                if (order != null)
                {
                    db.CustomerOrders.Remove(order);
                    db.SaveChanges();
                }

                LoadOrders();
            }
            catch (Exception ex)
            {
                var details = ex.InnerException?.Message ?? ex.Message;

                MessageBox.Show($"Не удалось удалить заказ: {details}",
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Products_Click(object sender, RoutedEventArgs e)
        {
            new Towars(_user).Show();
            Close();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            new Login().Show();
            Close();
        }
    }

    public class OrderCard
    {
        public long Id { get; set; }

        public string Article { get; set; } = "";

        public string Status { get; set; } = "";

        public string PickupPoint { get; set; } = "";

        public DateOnly OrderDate { get; set; }

        public DateOnly? IssueDate { get; set; }


        public string OrderDateText => OrderDate.ToString("dd.MM.yyyy");

        public string IssueDateText => IssueDate.HasValue ? IssueDate.Value.ToString("dd.MM.yyyy") : "—";


    }
}