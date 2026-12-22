namespace ECommerce.Domain.Catalog;

public sealed class Category
{
    private Category() { }

    private Category(string name, string slug, string? description, int displayOrder)
    {
        Id = Guid.NewGuid();
        Name = name;
        Slug = slug;
        Description = Normalize(description);
        DisplayOrder = displayOrder;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }

    public static Category Create(string name, string slug, string? description, int displayOrder)
    {
        Validate(name, slug, displayOrder);
        return new Category(name.Trim(), slug.Trim().ToLowerInvariant(), description, displayOrder);
    }

    public void Update(string name, string slug, string? description, int displayOrder)
    {
        Validate(name, slug, displayOrder);
        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Description = Normalize(description);
        DisplayOrder = displayOrder;
    }

    public void Deactivate() => IsActive = false;

    private static void Validate(string name, string slug, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100) throw new ArgumentException("A category name up to 100 characters is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug) || slug.Trim().Length > 120) throw new ArgumentException("A category slug up to 120 characters is required.", nameof(slug));
        if (displayOrder < 0) throw new ArgumentOutOfRangeException(nameof(displayOrder));
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
