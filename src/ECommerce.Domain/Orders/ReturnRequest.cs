namespace ECommerce.Domain.Orders;

public enum ReturnRequestStatus
{
    Pending,
    Approved,
    Rejected,
    Completed
}

public sealed record ReturnRequestItemInput(Guid OrderId, Guid OrderItemId, Guid ProductId, string ProductName, int Quantity, decimal UnitPrice);

public sealed class ReturnRequest
{
    private readonly List<ReturnRequestItem> _items = [];
    private ReturnRequest() { }

    private ReturnRequest(Guid orderId, Guid userId, string reason, DateTimeOffset createdAtUtc)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        UserId = userId;
        Reason = reason.Trim();
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
        Status = ReturnRequestStatus.Pending;
        Version = Guid.NewGuid();
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid UserId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public ReturnRequestStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public Guid Version { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }
    public string? DecisionNote { get; private set; }
    public IReadOnlyCollection<ReturnRequestItem> Items => _items.AsReadOnly();

    public void Decide(Guid expectedVersion, ReturnRequestStatus decision, Guid adminUserId, string? note, DateTimeOffset decidedAtUtc)
    {
        if (expectedVersion == Guid.Empty || expectedVersion != Version)
            throw new ReturnRequestConcurrencyException();
        if (Status != ReturnRequestStatus.Pending)
            throw new InvalidReturnRequestTransitionException(Status, decision);
        if (decision is not (ReturnRequestStatus.Approved or ReturnRequestStatus.Rejected))
            throw new ArgumentOutOfRangeException(nameof(decision), "Return requests can only be approved or rejected.");
        if (adminUserId == Guid.Empty)
            throw new ArgumentException("An admin user is required.", nameof(adminUserId));
        if (note?.Trim().Length > 1000 || decision == ReturnRequestStatus.Rejected && string.IsNullOrWhiteSpace(note))
            throw new ArgumentException("A rejection reason is required and decision notes cannot exceed 1000 characters.", nameof(note));
        if (decidedAtUtc.Offset != TimeSpan.Zero || decidedAtUtc < CreatedAtUtc)
            throw new ArgumentException("Decision time must be UTC and cannot precede the request.", nameof(decidedAtUtc));

        Status = decision;
        DecidedByUserId = adminUserId;
        DecidedAtUtc = decidedAtUtc;
        DecisionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        UpdatedAtUtc = decidedAtUtc;
        Version = Guid.NewGuid();
    }

    public static ReturnRequest Create(Guid orderId, Guid userId, string reason, IEnumerable<ReturnRequestItemInput> items, DateTimeOffset createdAtUtc)
    {
        if (orderId == Guid.Empty || userId == Guid.Empty)
            throw new ArgumentException("Order and user are required.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
            throw new ArgumentException("A return reason between 1 and 1000 characters is required.", nameof(reason));
        ArgumentNullException.ThrowIfNull(items);
        if (createdAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Return request timestamp must be UTC.", nameof(createdAtUtc));

        var itemInputs = items.ToArray();
        if (itemInputs.Length == 0 || itemInputs.Any(item => item.OrderId != orderId || item.OrderItemId == Guid.Empty || item.ProductId == Guid.Empty ||
            string.IsNullOrWhiteSpace(item.ProductName) || item.Quantity is < 1 or > 99 || item.UnitPrice <= 0m ||
            decimal.Round(item.UnitPrice, 2) != item.UnitPrice) ||
            itemInputs.Select(item => item.OrderItemId).Distinct().Count() != itemInputs.Length)
            throw new ArgumentException("Return request must contain unique, valid order items.", nameof(items));

        var request = new ReturnRequest(orderId, userId, reason, createdAtUtc);
        foreach (var item in itemInputs)
            request._items.Add(ReturnRequestItem.Create(request.Id, orderId, item));
        return request;
    }
}

public sealed class ReturnRequestConcurrencyException : Exception
{
    public ReturnRequestConcurrencyException() : base("Return request changed since it was read. Reload it and retry.") { }
}

public sealed class InvalidReturnRequestTransitionException : Exception
{
    public InvalidReturnRequestTransitionException(ReturnRequestStatus current, ReturnRequestStatus requested)
        : base($"Cannot transition return request from {current} to {requested}.") { }
}

public sealed class ReturnRequestItem
{
    private ReturnRequestItem() { }
    private ReturnRequestItem(Guid returnRequestId, Guid orderId, ReturnRequestItemInput input)
    {
        Id = Guid.NewGuid();
        ReturnRequestId = returnRequestId;
        OrderId = orderId;
        OrderItemId = input.OrderItemId;
        ProductId = input.ProductId;
        ProductName = input.ProductName.Trim();
        Quantity = input.Quantity;
        UnitPrice = input.UnitPrice;
    }

    public Guid Id { get; private set; }
    public Guid ReturnRequestId { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid OrderItemId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    internal static ReturnRequestItem Create(Guid returnRequestId, Guid orderId, ReturnRequestItemInput input) => new(returnRequestId, orderId, input);
}
