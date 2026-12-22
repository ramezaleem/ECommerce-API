namespace ECommerce.Domain.Customers;

public sealed class WishlistItem
{
    private WishlistItem() { }

    private WishlistItem(Guid userAccountId, Guid productId, DateTimeOffset addedAtUtc)
    {
        Id = Guid.NewGuid();
        UserAccountId = userAccountId;
        ProductId = productId;
        AddedAtUtc = addedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public Guid ProductId { get; private set; }
    public DateTimeOffset AddedAtUtc { get; private set; }

    public static WishlistItem Create(Guid userAccountId, Guid productId, DateTimeOffset addedAtUtc)
    {
        if (userAccountId == Guid.Empty) throw new ArgumentException("A user account is required.", nameof(userAccountId));
        if (productId == Guid.Empty) throw new ArgumentException("A product is required.", nameof(productId));
        if (addedAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Wishlist timestamps must be UTC.", nameof(addedAtUtc));
        return new WishlistItem(userAccountId, productId, addedAtUtc);
    }
}
