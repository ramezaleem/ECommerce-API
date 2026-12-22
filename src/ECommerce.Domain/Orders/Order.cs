namespace ECommerce.Domain.Orders;

public enum OrderStatus
{
    PendingPayment,
    Confirmed,
    PaymentFailed,
    Cancelled,
    Processing,
    Shipped,
    Delivered
}

public sealed record OrderShippingAddressSnapshot(
    string RecipientName,
    string PhoneNumber,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? StateOrProvince,
    string PostalCode,
    string CountryCode);

public sealed record OrderItemInput(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity);

public sealed class Order
{
    private readonly List<OrderItem> _items = [];
    private readonly List<OrderStatusHistory> _statusHistory = [];

    private Order() { }

    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public OrderStatus Status { get; private set; }
    public Guid Version { get; private set; }
    public string ShippingRecipientName { get; private set; } = string.Empty;
    public string ShippingPhoneNumber { get; private set; } = string.Empty;
    public string ShippingAddressLine1 { get; private set; } = string.Empty;
    public string? ShippingAddressLine2 { get; private set; }
    public string ShippingCity { get; private set; } = string.Empty;
    public string? ShippingStateOrProvince { get; private set; }
    public string ShippingPostalCode { get; private set; } = string.Empty;
    public string ShippingCountryCode { get; private set; } = string.Empty;
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Shipping { get; private set; }
    public decimal Tax { get; private set; }
    public decimal ServiceCharge { get; private set; }
    public decimal Total { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    public static Order Create(
        Guid userAccountId,
        OrderShippingAddressSnapshot address,
        IEnumerable<OrderItemInput> items,
        decimal subtotal,
        decimal discount,
        decimal shipping,
        decimal tax,
        decimal serviceCharge,
        DateTimeOffset createdAtUtc)
    {
        if (userAccountId == Guid.Empty) throw new ArgumentException("A user account is required.", nameof(userAccountId));
        ArgumentNullException.ThrowIfNull(address);
        ArgumentNullException.ThrowIfNull(items);
        ValidateAddress(address);
        if (createdAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Order timestamps must be UTC.", nameof(createdAtUtc));

        var itemInputs = items.ToArray();
        if (itemInputs.Length == 0) throw new ArgumentException("An order must contain at least one item.", nameof(items));

        foreach (var item in itemInputs)
        {
            if (item.ProductId == Guid.Empty || string.IsNullOrWhiteSpace(item.ProductName))
                throw new ArgumentException("Each order item requires a product ID and name.", nameof(items));
            ValidateMoney(item.UnitPrice, nameof(items), allowZero: false);
            if (item.Quantity is < 1 or > 99) throw new ArgumentOutOfRangeException(nameof(items), "Order item quantity must be between 1 and 99.");
        }

        ValidateMoney(subtotal, nameof(subtotal));
        ValidateMoney(discount, nameof(discount));
        ValidateMoney(shipping, nameof(shipping));
        ValidateMoney(tax, nameof(tax));
        ValidateMoney(serviceCharge, nameof(serviceCharge));
        if (discount > subtotal) throw new ArgumentOutOfRangeException(nameof(discount));

        var calculatedSubtotal = decimal.Round(itemInputs.Sum(item => item.UnitPrice * item.Quantity), 2, MidpointRounding.AwayFromZero);
        var total = decimal.Round(subtotal - discount + shipping + tax + serviceCharge, 2, MidpointRounding.AwayFromZero);
        if (calculatedSubtotal != subtotal) throw new ArgumentException("Order subtotal must equal the sum of item snapshots.", nameof(subtotal));

        var order = new Order
        {
            Id = Guid.NewGuid(),
            UserAccountId = userAccountId,
            Status = OrderStatus.PendingPayment,
            Version = Guid.NewGuid(),
            ShippingRecipientName = address.RecipientName.Trim(),
            ShippingPhoneNumber = address.PhoneNumber.Trim(),
            ShippingAddressLine1 = address.AddressLine1.Trim(),
            ShippingAddressLine2 = Normalize(address.AddressLine2),
            ShippingCity = address.City.Trim(),
            ShippingStateOrProvince = Normalize(address.StateOrProvince),
            ShippingPostalCode = address.PostalCode.Trim(),
            ShippingCountryCode = address.CountryCode.Trim().ToUpperInvariant(),
            Subtotal = subtotal,
            Discount = discount,
            Shipping = shipping,
            Tax = tax,
            ServiceCharge = serviceCharge,
            Total = total,
            CreatedAtUtc = createdAtUtc,
            UpdatedAtUtc = createdAtUtc
        };

        foreach (var item in itemInputs)
        {
            order._items.Add(OrderItem.Create(order.Id, item));
        }
        order._statusHistory.Add(OrderStatusHistory.Create(order.Id, null, OrderStatus.PendingPayment, createdAtUtc, 1, null));

        return order;
    }

    public void ConfirmPayment(DateTimeOffset updatedAtUtc) => Transition(OrderStatus.Confirmed, updatedAtUtc);
    public void MarkPaymentFailed(DateTimeOffset updatedAtUtc) => Transition(OrderStatus.PaymentFailed, updatedAtUtc);
    public void Cancel(DateTimeOffset updatedAtUtc) => Transition(OrderStatus.Cancelled, updatedAtUtc);

    public void AdvanceFulfillmentStatus(OrderStatus target, Guid changedByUserId, DateTimeOffset updatedAtUtc)
    {
        if (changedByUserId == Guid.Empty)
        {
            throw new ArgumentException("An admin actor is required.", nameof(changedByUserId));
        }

        var expectedTarget = Status switch
        {
            OrderStatus.Confirmed => OrderStatus.Processing,
            OrderStatus.Processing => OrderStatus.Shipped,
            OrderStatus.Shipped => OrderStatus.Delivered,
            _ => (OrderStatus?)null
        };

        if (expectedTarget is null || target != expectedTarget.Value)
        {
            throw new InvalidOrderStateTransitionException(Status, target);
        }

        ApplyTransition(target, updatedAtUtc, changedByUserId);
    }

    private void Transition(OrderStatus target, DateTimeOffset updatedAtUtc)
    {
        if (Status != OrderStatus.PendingPayment) throw new InvalidOrderStateTransitionException(Status, target);
        if (updatedAtUtc.Offset != TimeSpan.Zero || updatedAtUtc < CreatedAtUtc)
            throw new ArgumentException("Order update time must be UTC and cannot precede creation.", nameof(updatedAtUtc));
        ApplyTransition(target, updatedAtUtc, null);
    }

    private void ApplyTransition(OrderStatus target, DateTimeOffset updatedAtUtc, Guid? changedByUserId)
    {
        if (updatedAtUtc.Offset != TimeSpan.Zero || updatedAtUtc < CreatedAtUtc)
            throw new ArgumentException("Order update time must be UTC and cannot precede creation.", nameof(updatedAtUtc));
        var previousStatus = Status;
        Status = target;
        Version = Guid.NewGuid();
        UpdatedAtUtc = updatedAtUtc;
        _statusHistory.Add(OrderStatusHistory.Create(Id, previousStatus, target, updatedAtUtc, _statusHistory.Count + 1, changedByUserId));
    }

    private static void ValidateAddress(OrderShippingAddressSnapshot address)
    {
        if (string.IsNullOrWhiteSpace(address.RecipientName) || string.IsNullOrWhiteSpace(address.PhoneNumber) ||
            string.IsNullOrWhiteSpace(address.AddressLine1) || string.IsNullOrWhiteSpace(address.City) ||
            string.IsNullOrWhiteSpace(address.PostalCode) || address.CountryCode?.Length != 2)
            throw new ArgumentException("A complete shipping address snapshot is required.", nameof(address));
    }

    private static void ValidateMoney(decimal value, string parameterName, bool allowZero = true)
    {
        if (value < (allowZero ? 0m : 0.01m) || value > 9_999_999_999_999_999.99m || decimal.Round(value, 2) != value)
            throw new ArgumentOutOfRangeException(parameterName, "Money must be non-negative and have no more than two decimal places.");
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class OrderItem
{
    private OrderItem() { }

    private OrderItem(Guid orderId, OrderItemInput input)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        ProductId = input.ProductId;
        ProductName = input.ProductName.Trim();
        UnitPrice = input.UnitPrice;
        Quantity = input.Quantity;
        LineTotal = decimal.Round(input.UnitPrice * input.Quantity, 2, MidpointRounding.AwayFromZero);
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }

    internal static OrderItem Create(Guid orderId, OrderItemInput input) => new(orderId, input);
}

public sealed class OrderStatusHistory
{
    private OrderStatusHistory() { }

    private OrderStatusHistory(
        Guid orderId,
        OrderStatus? fromStatus,
        OrderStatus toStatus,
        DateTimeOffset changedAtUtc,
        int sequence,
        Guid? changedByUserId)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedAtUtc = changedAtUtc;
        Sequence = sequence;
        ChangedByUserId = changedByUserId;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public OrderStatus? FromStatus { get; private set; }
    public OrderStatus ToStatus { get; private set; }
    public DateTimeOffset ChangedAtUtc { get; private set; }
    public int Sequence { get; private set; }
    public Guid? ChangedByUserId { get; private set; }

    internal static OrderStatusHistory Create(
        Guid orderId,
        OrderStatus? fromStatus,
        OrderStatus toStatus,
        DateTimeOffset changedAtUtc,
        int sequence,
        Guid? changedByUserId) => new(orderId, fromStatus, toStatus, changedAtUtc, sequence, changedByUserId);
}

public sealed class InvalidOrderStateTransitionException : Exception
{
    public InvalidOrderStateTransitionException(OrderStatus current, OrderStatus requested)
        : base($"Cannot transition order from {current} to {requested}.") { }
}
