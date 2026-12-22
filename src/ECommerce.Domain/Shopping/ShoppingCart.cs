namespace ECommerce.Domain.Shopping;

public sealed class ShoppingCart
{
    private ShoppingCart() { }

    private ShoppingCart(Guid userAccountId, DateTimeOffset createdAtUtc)
    {
        Id = Guid.NewGuid();
        UserAccountId = userAccountId;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void Touch(DateTimeOffset updatedAtUtc)
    {
        if (updatedAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Cart timestamps must be UTC.", nameof(updatedAtUtc));
        UpdatedAtUtc = updatedAtUtc;
    }

    public static ShoppingCart Create(Guid userAccountId, DateTimeOffset createdAtUtc)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new ArgumentException("A user account is required.", nameof(userAccountId));
        }

        if (createdAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Cart timestamps must be UTC.", nameof(createdAtUtc));
        }

        return new ShoppingCart(userAccountId, createdAtUtc);
    }
}

public sealed class ShoppingCartItem
{
    private ShoppingCartItem() { }

    private ShoppingCartItem(Guid cartId, Guid productId, int quantity)
    {
        Id = Guid.NewGuid();
        CartId = cartId;
        ProductId = productId;
        Quantity = quantity;
    }

    public Guid Id { get; private set; }
    public Guid CartId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }

    public void SetQuantity(int quantity)
    {
        if (quantity is < 1 or > 99) throw new ArgumentOutOfRangeException(nameof(quantity));
        Quantity = quantity;
    }

    public static ShoppingCartItem Create(Guid cartId, Guid productId, int quantity)
    {
        if (cartId == Guid.Empty || productId == Guid.Empty)
        {
            throw new ArgumentException("Cart and product are required.");
        }

        if (quantity is < 1 or > 99)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Cart quantity must be between 1 and 99.");
        }

        return new ShoppingCartItem(cartId, productId, quantity);
    }
}
