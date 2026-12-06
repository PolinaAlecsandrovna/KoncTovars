using System;
using System.Collections.Generic;

namespace KoncTovars.Models;

/// <summary>
/// Заказы клиентов
/// </summary>
public partial class CustomerOrder
{
    public long OrderId { get; set; }

    /// <summary>
    /// Артикул заказа, генерируется автоматически (KM-001001)
    /// </summary>
    public string Article { get; set; } = null!;

    public long? UserId { get; set; }

    public short OrderStatusId { get; set; }

    public short PickupPointId { get; set; }

    public DateOnly OrderDate { get; set; }

    /// <summary>
    /// Дата выдачи заказа, NULL — ещё не выдан
    /// </summary>
    public DateOnly? IssueDate { get; set; }

    /// <summary>
    /// Код получения заказа из файла импорта
    /// </summary>
    public string? ReceiveCode { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual OrderStatus OrderStatus { get; set; } = null!;

    public virtual PickupPoint PickupPoint { get; set; } = null!;

    public virtual AppUser? User { get; set; }
}