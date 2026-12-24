-- Idempotent demo catalog seed for ECommerceApiDb.
-- Inserts missing categories/products by slug and preserves existing rows.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL OR OBJECT_ID(N'dbo.Products', N'U') IS NULL
    THROW 51000, 'Categories/Products tables are missing. Apply the API database migrations first.', 1;

BEGIN TRANSACTION;

DECLARE @Categories TABLE
(
    Name nvarchar(100) NOT NULL,
    Slug nvarchar(120) NOT NULL,
    Description nvarchar(500) NULL,
    DisplayOrder int NOT NULL
);

INSERT INTO @Categories (Name, Slug, Description, DisplayOrder)
VALUES
    (N'Electronics', N'electronics', N'Everyday technology and accessories.', 1),
    (N'Men''s Fashion', N'mens-fashion', N'Casual essentials and everyday style for men.', 2),
    (N'Women''s Fashion', N'womens-fashion', N'Clothing and accessories for every occasion.', 3),
    (N'Home & Lifestyle', N'home-lifestyle', N'Useful pieces for a comfortable home.', 4),
    (N'Beauty & Health', N'beauty-health', N'Personal care and wellness essentials.', 5);

INSERT INTO dbo.Categories (Id, Name, Slug, Description, DisplayOrder, IsActive)
SELECT NEWID(), seed.Name, seed.Slug, seed.Description, seed.DisplayOrder, 1
FROM @Categories AS seed
WHERE NOT EXISTS (SELECT 1 FROM dbo.Categories AS existing WHERE existing.Slug = seed.Slug);

DECLARE @Products TABLE
(
    Name nvarchar(150) NOT NULL,
    Slug nvarchar(160) NOT NULL,
    Description nvarchar(2000) NOT NULL,
    Price decimal(18,2) NOT NULL,
    StockQuantity int NOT NULL,
    CategorySlug nvarchar(120) NOT NULL,
    IsFeatured bit NOT NULL
);

INSERT INTO @Products (Name, Slug, Description, Price, StockQuantity, CategorySlug, IsFeatured)
VALUES
    (N'Everyday Wireless Earbuds', N'everyday-wireless-earbuds', N'Comfortable wireless earbuds with a compact charging case.', 1299.00, 35, N'electronics', 1),
    (N'Active Smart Watch', N'active-smart-watch', N'Smart watch with activity tracking and a bright touch display.', 2499.00, 18, N'electronics', 1),
    (N'Portable Bluetooth Speaker', N'portable-bluetooth-speaker', N'Portable speaker for music at home or outdoors.', 1799.00, 22, N'electronics', 0),
    (N'USB-C Fast Charger', N'usb-c-fast-charger', N'Compact USB-C wall charger for compatible devices.', 599.00, 60, N'electronics', 0),
    (N'Adjustable Laptop Stand', N'adjustable-laptop-stand', N'Foldable aluminum stand with adjustable viewing angles.', 899.00, 27, N'electronics', 0),
    (N'Classic Cotton T-Shirt', N'classic-cotton-t-shirt', N'Soft cotton crew-neck tee for everyday wear.', 449.00, 50, N'mens-fashion', 1),
    (N'Everyday Zip Hoodie', N'everyday-zip-hoodie', N'Mid-weight zip hoodie with two front pockets.', 1199.00, 24, N'mens-fashion', 0),
    (N'Straight Fit Denim Jeans', N'straight-fit-denim-jeans', N'Straight-leg denim with a comfortable everyday fit.', 1399.00, 16, N'mens-fashion', 0),
    (N'Lightweight Running Shoes', N'lightweight-running-shoes', N'Lightweight trainers with a cushioned sole.', 1899.00, 20, N'mens-fashion', 1),
    (N'Ribbed Knit Cardigan', N'ribbed-knit-cardigan', N'Soft ribbed cardigan designed for easy layering.', 1299.00, 14, N'womens-fashion', 1),
    (N'Everyday Shoulder Bag', N'everyday-shoulder-bag', N'Roomy shoulder bag with an adjustable strap and inner pocket.', 1599.00, 12, N'womens-fashion', 0),
    (N'Floral Day Dress', N'floral-day-dress', N'Lightweight day dress with a relaxed fit.', 1749.00, 11, N'womens-fashion', 1),
    (N'Classic White Sneakers', N'classic-white-sneakers', N'Low-top sneakers with a clean design and cushioned insole.', 1699.00, 19, N'womens-fashion', 0),
    (N'Ceramic Pour-Over Set', N'ceramic-pour-over-set', N'Ceramic coffee dripper and matching server for home brewing.', 999.00, 17, N'home-lifestyle', 1),
    (N'Warm Glow Table Lamp', N'warm-glow-table-lamp', N'Compact table lamp for a soft, warm evening light.', 1399.00, 9, N'home-lifestyle', 0),
    (N'Cotton Throw Blanket', N'cotton-throw-blanket', N'Lightweight woven cotton throw for a sofa or bed.', 1099.00, 21, N'home-lifestyle', 0),
    (N'Stackable Storage Baskets', N'stackable-storage-baskets', N'Set of three baskets for tidy shelves and counters.', 749.00, 30, N'home-lifestyle', 0),
    (N'Hydrating Face Serum', N'hydrating-face-serum', N'Lightweight daily face serum for a simple skincare routine.', 699.00, 28, N'beauty-health', 1),
    (N'Daily Moisturizing Cream', N'daily-moisturizing-cream', N'Everyday moisturizer with a smooth, non-greasy finish.', 549.00, 34, N'beauty-health', 0),
    (N'Mineral Sunscreen SPF 50', N'mineral-sunscreen-spf-50', N'Daily broad-spectrum sunscreen for face and body.', 799.00, 25, N'beauty-health', 0);

INSERT INTO dbo.Products
    (Id, Name, Slug, Description, Price, StockQuantity, CategoryId, IsFeatured, IsActive, CreatedAtUtc, Version)
SELECT NEWID(), seed.Name, seed.Slug, seed.Description, seed.Price, seed.StockQuantity,
       category.Id, seed.IsFeatured, 1, SYSUTCDATETIME(), NEWID()
FROM @Products AS seed
INNER JOIN dbo.Categories AS category ON category.Slug = seed.CategorySlug AND category.IsActive = 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.Products AS existing WHERE existing.Slug = seed.Slug);

COMMIT TRANSACTION;

SELECT
    (SELECT COUNT(*) FROM dbo.Categories WHERE Slug IN (N'electronics', N'mens-fashion', N'womens-fashion', N'home-lifestyle', N'beauty-health')) AS SeedCategoryCount,
    (SELECT COUNT(*) FROM dbo.Products WHERE Slug IN (
        N'everyday-wireless-earbuds', N'active-smart-watch', N'portable-bluetooth-speaker', N'usb-c-fast-charger', N'adjustable-laptop-stand',
        N'classic-cotton-t-shirt', N'everyday-zip-hoodie', N'straight-fit-denim-jeans', N'lightweight-running-shoes',
        N'ribbed-knit-cardigan', N'everyday-shoulder-bag', N'floral-day-dress', N'classic-white-sneakers',
        N'ceramic-pour-over-set', N'warm-glow-table-lamp', N'cotton-throw-blanket', N'stackable-storage-baskets',
        N'hydrating-face-serum', N'daily-moisturizing-cream', N'mineral-sunscreen-spf-50')) AS SeedProductCount;
