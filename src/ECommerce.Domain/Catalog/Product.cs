namespace ECommerce.Domain.Catalog;

public sealed class Product
{
    private Product() { }

    private Product(
        string name,
        string slug,
        string? description,
        decimal price,
        int stock,
        Guid categoryId,
        bool isFeatured,
        DateTimeOffset createdAtUtc)
    {
        Id = Guid.NewGuid();
        Name = name;
        Slug = slug;
        Description = Normalize(description);
        Price = price;
        StockQuantity = stock;
        CategoryId = categoryId;
        IsFeatured = isFeatured;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
        Version = Guid.NewGuid();
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public Guid CategoryId { get; private set; }
    public bool IsFeatured { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid Version { get; private set; }

    public static Product Create(
        string name,
        string slug,
        string? description,
        decimal price,
        int stock,
        Guid categoryId,
        bool isFeatured,
        DateTimeOffset createdAtUtc)
    {
        Validate(name, slug, price, stock, categoryId);
        if (createdAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Product creation time must be UTC.", nameof(createdAtUtc));
        }

        return new Product(name.Trim(), slug.Trim().ToLowerInvariant(), description, price, stock, categoryId, isFeatured, createdAtUtc);
    }

    public void Update(
        Guid expectedVersion,
        string name,
        string slug,
        string? description,
        decimal price,
        int stock,
        Guid categoryId,
        bool isFeatured)
    {
        EnsureVersion(expectedVersion);
        Validate(name, slug, price, stock, categoryId);
        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Description = Normalize(description);
        Price = price;
        StockQuantity = stock;
        CategoryId = categoryId;
        IsFeatured = isFeatured;
        Version = Guid.NewGuid();
    }

    public void Deactivate(Guid expectedVersion)
    {
        EnsureVersion(expectedVersion);
        IsActive = false;
        IsFeatured = false;
        Version = Guid.NewGuid();
    }

    private void EnsureVersion(Guid expectedVersion)
    {
        if (expectedVersion == Guid.Empty || expectedVersion != Version)
        {
            throw new ProductConcurrencyException();
        }
    }

    private static void Validate(string name, string slug, decimal price, int stock, Guid categoryId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
        {
            throw new ArgumentException("Product name is required and cannot exceed 150 characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(slug) || slug.Trim().Length > 160)
        {
            throw new ArgumentException("Product slug is required and cannot exceed 160 characters.", nameof(slug));
        }

        if (price < 0.01m || price > 999_999_999m || decimal.Round(price, 2) != price)
        {
            throw new ArgumentOutOfRangeException(nameof(price));
        }

        if (stock < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stock));
        }

        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("A category is required.", nameof(categoryId));
        }
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class ProductConcurrencyException : Exception
{
    public ProductConcurrencyException() : base("Product changed since it was read. Reload it and retry.") { }
}
