using ECommerce.Domain.Catalog;
using ECommerce.Domain.Customers;
using ECommerce.Domain.Identity;
using ECommerce.Domain.Payments;
using ECommerce.Domain.Shopping;
using ECommerce.Domain.Orders;
using ECommerce.Domain.Inventory;
using ECommerce.Domain.Coupons;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext ( DbContextOptions<ApplicationDbContext> options ) : base(options) { }

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<SavedPaymentMethod> SavedPaymentMethods => Set<SavedPaymentMethod>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<ReturnRequestItem> ReturnRequestItems => Set<ReturnRequestItem>();
    public DbSet<ShoppingCart> ShoppingCarts => Set<ShoppingCart>();
    public DbSet<ShoppingCartItem> ShoppingCartItems => Set<ShoppingCartItem>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CouponUsage> CouponUsages => Set<CouponUsage>();

    protected override void OnModelCreating ( ModelBuilder modelBuilder )
    {
        var account = modelBuilder.Entity<UserAccount>();
        account.ToTable("UserAccounts");
        account.HasKey(user => user.Id);
        account.Property(user => user.Email).HasMaxLength(320).IsRequired();
        account.Property(user => user.NormalizedEmail).HasMaxLength(320).IsRequired();
        account.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
        account.Property(user => user.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        account.Property(user => user.EmailVerifiedAtUtc).HasColumnType("datetimeoffset");
        account.Property(user => user.DisplayName).HasMaxLength(100);
        account.Property(user => user.PhoneNumber).HasMaxLength(32);
        account.HasIndex(user => user.NormalizedEmail).IsUnique().HasDatabaseName("UX_UserAccounts_NormalizedEmail");

        var refreshToken = modelBuilder.Entity<RefreshToken>();
        refreshToken.ToTable("RefreshTokens");
        refreshToken.HasKey(token => token.Id);
        refreshToken.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
        refreshToken.Property(token => token.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        refreshToken.Property(token => token.ExpiresAtUtc).HasColumnType("datetimeoffset").IsRequired();
        refreshToken.Property(token => token.RevokedAtUtc).HasColumnType("datetimeoffset");
        refreshToken.Property(token => token.ReplacedByTokenHash).HasMaxLength(64);
        refreshToken.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("UX_RefreshTokens_TokenHash");
        refreshToken.HasIndex(token => new { token.FamilyId, token.RevokedAtUtc });
        refreshToken.HasOne<UserAccount>().WithMany().HasForeignKey(token => token.UserAccountId).OnDelete(DeleteBehavior.Cascade);

        var address = modelBuilder.Entity<Address>();
        address.ToTable("Addresses");
        address.HasKey(x => x.Id);
        address.Property(x => x.RecipientName).HasMaxLength(150).IsRequired();
        address.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
        address.Property(x => x.AddressLine1).HasMaxLength(200).IsRequired();
        address.Property(x => x.AddressLine2).HasMaxLength(200);
        address.Property(x => x.City).HasMaxLength(100).IsRequired();
        address.Property(x => x.StateOrProvince).HasMaxLength(100);
        address.Property(x => x.PostalCode).HasMaxLength(20).IsRequired();
        address.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
        address.HasIndex(x => x.UserAccountId).HasDatabaseName("IX_Addresses_UserAccountId");
        address.HasOne<UserAccount>().WithMany().HasForeignKey(x => x.UserAccountId).OnDelete(DeleteBehavior.Cascade);

        var paymentMethod = modelBuilder.Entity<SavedPaymentMethod>();
        paymentMethod.ToTable("SavedPaymentMethods");
        paymentMethod.HasKey(method => method.Id);
        paymentMethod.Property(method => method.Provider).HasMaxLength(40).IsRequired();
        paymentMethod.Property(method => method.ProviderMethodReference).HasMaxLength(256).IsRequired();
        paymentMethod.Property(method => method.Brand).HasMaxLength(40).IsRequired();
        paymentMethod.Property(method => method.Last4).HasMaxLength(4).IsRequired();
        paymentMethod.Property(method => method.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        paymentMethod.HasIndex(method => method.UserAccountId).HasDatabaseName("IX_SavedPaymentMethods_UserAccountId");
        paymentMethod.HasIndex(method => new { method.UserAccountId, method.Provider, method.ProviderMethodReference }).IsUnique().HasDatabaseName("UX_SavedPaymentMethods_User_Provider_Reference");
        paymentMethod.HasOne<UserAccount>().WithMany().HasForeignKey(method => method.UserAccountId).OnDelete(DeleteBehavior.Cascade);

        var category = modelBuilder.Entity<Category>();
        category.ToTable("Categories");
        category.HasKey(item => item.Id);
        category.Property(item => item.Name).HasMaxLength(100).IsRequired();
        category.Property(item => item.Slug).HasMaxLength(120).IsRequired();
        category.Property(item => item.Description).HasMaxLength(500);
        category.HasIndex(item => item.Slug).IsUnique().HasDatabaseName("UX_Categories_Slug");
        category.HasIndex(item => new { item.IsActive, item.DisplayOrder });

        var product = modelBuilder.Entity<Product>();
        product.ToTable("Products", table =>
            table.HasCheckConstraint("CK_Products_StockQuantity_NonNegative", "[StockQuantity] >= 0"));
        product.HasKey(item => item.Id);
        product.Property(item => item.Name).HasMaxLength(150).IsRequired();
        product.Property(item => item.Slug).HasMaxLength(160).IsRequired();
        product.Property(item => item.Description).HasMaxLength(2000);
        product.Property(item => item.Price).HasPrecision(18, 2).IsRequired();
        product.Property(item => item.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        product.Property(item => item.Version).IsConcurrencyToken().IsRequired();
        product.HasIndex(item => item.Slug).IsUnique().HasDatabaseName("UX_Products_Slug");
        product.HasIndex(item => new { item.CategoryId, item.IsActive });
        product.HasIndex(item => new { item.IsActive, item.CreatedAtUtc }).HasDatabaseName("IX_Products_Active_CreatedAtUtc");
        product.HasIndex(item => new { item.IsActive, item.Price, item.Id }).HasDatabaseName("IX_Products_Active_Price");
        product.HasIndex(item => new { item.IsActive, item.Name, item.Id }).HasDatabaseName("IX_Products_Active_Name");
        product.HasIndex(item => new { item.IsActive, item.StockQuantity, item.Id }).HasDatabaseName("IX_Products_Active_Stock");
        product.HasIndex(item => new { item.IsActive, item.IsFeatured, item.CreatedAtUtc }).HasDatabaseName("IX_Products_Active_Featured_CreatedAtUtc");
        product.HasOne<Category>().WithMany().HasForeignKey(item => item.CategoryId).OnDelete(DeleteBehavior.Restrict);

        var review = modelBuilder.Entity<ProductReview>();
        review.ToTable("ProductReviews", table =>
        {
            table.HasCheckConstraint("CK_ProductReviews_Rating_Range", "[Rating] BETWEEN 1 AND 5");
            table.HasCheckConstraint("CK_ProductReviews_ModerationStatus_Valid", "[ModerationStatus] IN ('Pending', 'Approved', 'Rejected')");
        });
        review.HasKey(item => item.Id);
        review.Property(item => item.Rating).IsRequired();
        review.Property(item => item.Comment).HasMaxLength(2000);
        review.Property(item => item.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        review.Property(item => item.Version).IsConcurrencyToken().IsRequired();
        review.Property(item => item.ModerationStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        review.Property(item => item.ModeratedAtUtc).HasColumnType("datetimeoffset");
        review.Property(item => item.ModerationNote).HasMaxLength(500);
        review.HasIndex(item => new { item.ModerationStatus, item.CreatedAtUtc }).HasDatabaseName("IX_ProductReviews_Status_CreatedAtUtc");
        review.HasIndex(item => new { item.UserId, item.ProductId }).IsUnique().HasDatabaseName("UX_ProductReviews_User_Product");
        review.HasIndex(item => new { item.ProductId, item.CreatedAtUtc }).HasDatabaseName("IX_ProductReviews_Product_CreatedAtUtc");
        review.HasIndex(item => new { item.ProductId, item.ModerationStatus, item.Rating }).HasDatabaseName("IX_ProductReviews_Product_Status_Rating");
        review.HasIndex(item => item.OrderId).HasDatabaseName("IX_ProductReviews_OrderId");
        review.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        review.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        review.HasOne<Order>().WithMany().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Restrict);
        review.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.ModeratorUserId).OnDelete(DeleteBehavior.Restrict);

        var returnRequest = modelBuilder.Entity<ReturnRequest>();
        returnRequest.ToTable("ReturnRequests", table =>
        {
            table.HasCheckConstraint("CK_ReturnRequests_Status_Valid", "[Status] IN ('Pending', 'Approved', 'Rejected', 'Completed')");
            table.HasCheckConstraint("CK_ReturnRequests_Decision_Fields", "([Status] = 'Pending' AND [DecidedByUserId] IS NULL AND [DecidedAtUtc] IS NULL) OR ([Status] <> 'Pending' AND [DecidedByUserId] IS NOT NULL AND [DecidedAtUtc] IS NOT NULL)");
            table.HasCheckConstraint("CK_ReturnRequests_Rejection_Note", "[Status] <> 'Rejected' OR [DecisionNote] IS NOT NULL");
        });
        returnRequest.HasKey(item => item.Id);
        returnRequest.Property(item => item.Reason).HasMaxLength(1000).IsRequired();
        returnRequest.Property(item => item.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        returnRequest.Property(item => item.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        returnRequest.Property(item => item.UpdatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        returnRequest.Property(item => item.Version).IsConcurrencyToken().IsRequired();
        returnRequest.Property(item => item.DecidedAtUtc).HasColumnType("datetimeoffset");
        returnRequest.Property(item => item.DecisionNote).HasMaxLength(1000);
        returnRequest.HasAlternateKey(item => new { item.Id, item.OrderId }).HasName("AK_ReturnRequests_Id_Order");
        returnRequest.HasIndex(item => new { item.OrderId, item.Status, item.CreatedAtUtc }).HasDatabaseName("IX_ReturnRequests_Order_Status_CreatedAtUtc");
        returnRequest.HasIndex(item => new { item.UserId, item.CreatedAtUtc }).HasDatabaseName("IX_ReturnRequests_User_CreatedAtUtc");
        returnRequest.HasIndex(item => item.DecidedByUserId).HasDatabaseName("IX_ReturnRequests_DecidedByUserId");
        returnRequest.HasOne<Order>().WithMany().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Restrict);
        returnRequest.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        returnRequest.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
        returnRequest.Navigation(item => item.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        var returnRequestItem = modelBuilder.Entity<ReturnRequestItem>();
        returnRequestItem.ToTable("ReturnRequestItems", table =>
        {
            table.HasCheckConstraint("CK_ReturnRequestItems_Quantity_Positive", "[Quantity] > 0");
            table.HasCheckConstraint("CK_ReturnRequestItems_UnitPrice_Positive", "[UnitPrice] > 0");
        });
        returnRequestItem.HasKey(item => item.Id);
        returnRequestItem.Property(item => item.ProductName).HasMaxLength(150).IsRequired();
        returnRequestItem.Property(item => item.Quantity).IsRequired();
        returnRequestItem.Property(item => item.UnitPrice).HasPrecision(18, 2).IsRequired();
        returnRequestItem.HasIndex(item => new { item.ReturnRequestId, item.OrderItemId }).IsUnique().HasDatabaseName("UX_ReturnRequestItems_Request_OrderItem");
        returnRequestItem.HasIndex(item => item.OrderItemId).HasDatabaseName("IX_ReturnRequestItems_OrderItemId");
        returnRequestItem.HasIndex(item => new { item.OrderId, item.OrderItemId }).HasDatabaseName("IX_ReturnRequestItems_Order_OrderItem");
        returnRequestItem.HasOne<OrderItem>().WithMany()
            .HasForeignKey(item => new { item.OrderId, item.OrderItemId })
            .HasPrincipalKey(item => new { item.OrderId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        returnRequestItem.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        returnRequestItem.HasOne<ReturnRequest>().WithMany(item => item.Items)
            .HasForeignKey(item => new { item.ReturnRequestId, item.OrderId })
            .HasPrincipalKey(item => new { item.Id, item.OrderId })
            .OnDelete(DeleteBehavior.Cascade);

        var cart = modelBuilder.Entity<ShoppingCart>();
        cart.ToTable("ShoppingCarts");
        cart.HasKey(item => item.Id);
        cart.Property(item => item.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        cart.Property(item => item.UpdatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        cart.HasIndex(item => item.UserAccountId).IsUnique().HasDatabaseName("UX_ShoppingCarts_UserAccountId");
        cart.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.UserAccountId).OnDelete(DeleteBehavior.Cascade);

        var cartItem = modelBuilder.Entity<ShoppingCartItem>();
        cartItem.ToTable("ShoppingCartItems");
        cartItem.HasKey(item => item.Id);
        cartItem.Property(item => item.Quantity).IsRequired();
        cartItem.HasIndex(item => new { item.CartId, item.ProductId }).IsUnique().HasDatabaseName("UX_ShoppingCartItems_Cart_Product");
        cartItem.HasOne<ShoppingCart>().WithMany().HasForeignKey(item => item.CartId).OnDelete(DeleteBehavior.Cascade);
        cartItem.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);

        var wishlistItem = modelBuilder.Entity<WishlistItem>();
        wishlistItem.ToTable("WishlistItems");
        wishlistItem.HasKey(item => item.Id);
        wishlistItem.Property(item => item.AddedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        wishlistItem.HasIndex(item => new { item.UserAccountId, item.ProductId }).IsUnique().HasDatabaseName("UX_WishlistItems_User_Product");
        wishlistItem.HasIndex(item => new { item.UserAccountId, item.AddedAtUtc });
        wishlistItem.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.UserAccountId).OnDelete(DeleteBehavior.Cascade);
        wishlistItem.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Cascade);

        var order = modelBuilder.Entity<Order>();
        order.ToTable("Orders");
        order.HasKey(item => item.Id);
        order.Property(item => item.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        order.Property(item => item.Version).IsConcurrencyToken().IsRequired();
        order.Property(item => item.ShippingRecipientName).HasMaxLength(150).IsRequired();
        order.Property(item => item.ShippingPhoneNumber).HasMaxLength(32).IsRequired();
        order.Property(item => item.ShippingAddressLine1).HasMaxLength(200).IsRequired();
        order.Property(item => item.ShippingAddressLine2).HasMaxLength(200);
        order.Property(item => item.ShippingCity).HasMaxLength(100).IsRequired();
        order.Property(item => item.ShippingStateOrProvince).HasMaxLength(100);
        order.Property(item => item.ShippingPostalCode).HasMaxLength(20).IsRequired();
        order.Property(item => item.ShippingCountryCode).HasMaxLength(2).IsRequired();
        order.Property(item => item.Subtotal).HasPrecision(18, 2).IsRequired();
        order.Property(item => item.Discount).HasPrecision(18, 2).IsRequired();
        order.Property(item => item.Shipping).HasPrecision(18, 2).IsRequired();
        order.Property(item => item.Tax).HasPrecision(18, 2).IsRequired();
        order.Property(item => item.ServiceCharge).HasPrecision(18, 2).IsRequired();
        order.Property(item => item.Total).HasPrecision(18, 2).IsRequired();
        order.Property(item => item.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        order.Property(item => item.UpdatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        order.HasIndex(item => new { item.UserAccountId, item.CreatedAtUtc }).HasDatabaseName("IX_Orders_User_CreatedAtUtc");
        order.HasIndex(item => new { item.Status, item.CreatedAtUtc }).HasDatabaseName("IX_Orders_Status_CreatedAtUtc");
        order.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.UserAccountId).OnDelete(DeleteBehavior.Restrict);
        order.HasMany(item => item.Items).WithOne().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        order.Navigation(item => item.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        order.HasMany(item => item.StatusHistory).WithOne().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        order.Navigation(item => item.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        var orderItem = modelBuilder.Entity<OrderItem>();
        orderItem.ToTable("OrderItems");
        orderItem.HasKey(item => item.Id);
        orderItem.Property(item => item.ProductName).HasMaxLength(150).IsRequired();
        orderItem.Property(item => item.UnitPrice).HasPrecision(18, 2).IsRequired();
        orderItem.Property(item => item.LineTotal).HasPrecision(18, 2).IsRequired();
        orderItem.Property(item => item.Quantity).IsRequired();
        orderItem.HasIndex(item => item.OrderId).HasDatabaseName("IX_OrderItems_OrderId");
        orderItem.HasAlternateKey(item => new { item.OrderId, item.Id }).HasName("AK_OrderItems_Order_Id");

        var orderStatusHistory = modelBuilder.Entity<OrderStatusHistory>();
        orderStatusHistory.ToTable("OrderStatusHistory");
        orderStatusHistory.HasKey(item => item.Id);
        orderStatusHistory.Property(item => item.FromStatus).HasConversion<string>().HasMaxLength(32);
        orderStatusHistory.Property(item => item.ToStatus).HasConversion<string>().HasMaxLength(32).IsRequired();
        orderStatusHistory.Property(item => item.ChangedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        orderStatusHistory.Property(item => item.Sequence).IsRequired();
        orderStatusHistory.HasIndex(item => item.ChangedByUserId).HasDatabaseName("IX_OrderStatusHistory_ChangedByUserId");
        orderStatusHistory.HasIndex(item => new { item.OrderId, item.Sequence }).IsUnique().HasDatabaseName("UX_OrderStatusHistory_Order_Sequence");
        orderStatusHistory.HasIndex(item => new { item.OrderId, item.ChangedAtUtc }).HasDatabaseName("IX_OrderStatusHistory_Order_ChangedAtUtc");
        orderStatusHistory.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);

        var inventoryTransaction = modelBuilder.Entity<InventoryTransaction>();
        inventoryTransaction.ToTable("InventoryTransactions", table =>
        {
            table.HasCheckConstraint("CK_InventoryTransactions_QuantityDelta_NonZero", "[QuantityDelta] <> 0");
            table.HasCheckConstraint("CK_InventoryTransactions_ReturnRequest_Reason", "([Reason] = 'ReturnRestock' AND [ReturnRequestId] IS NOT NULL AND [QuantityDelta] > 0) OR ([Reason] <> 'ReturnRestock' AND [ReturnRequestId] IS NULL)");
        });
        inventoryTransaction.HasKey(item => item.Id);
        inventoryTransaction.Property(item => item.Reason).HasConversion<string>().HasMaxLength(40).IsRequired();
        inventoryTransaction.Property(item => item.QuantityDelta).IsRequired();
        inventoryTransaction.Property(item => item.CreatedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        inventoryTransaction.HasIndex(item => new { item.OrderId, item.ProductId, item.Reason, item.ReturnRequestId }).IsUnique()
            .HasDatabaseName("UX_InventoryTransactions_Order_Product_Reason");
        inventoryTransaction.HasIndex(item => new { item.ProductId, item.CreatedAtUtc })
            .HasDatabaseName("IX_InventoryTransactions_Product_CreatedAtUtc");
        inventoryTransaction.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        inventoryTransaction.HasOne<Order>().WithMany().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Restrict);
        inventoryTransaction.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        inventoryTransaction.HasOne<ReturnRequest>().WithMany().HasForeignKey(item => item.ReturnRequestId).OnDelete(DeleteBehavior.Restrict);

        var coupon = modelBuilder.Entity<Coupon>();
        coupon.ToTable("Coupons", table =>
        {
            table.HasCheckConstraint("CK_Coupons_DiscountValue_Positive", "[DiscountValue] > 0");
            table.HasCheckConstraint("CK_Coupons_MinimumSubtotal_NonNegative", "[MinimumOrderSubtotal] >= 0");
            table.HasCheckConstraint("CK_Coupons_RedemptionCounts_NonNegative", "[RedemptionCount] >= 0 AND ([MaximumRedemptions] IS NULL OR [MaximumRedemptions] > 0)");
            table.HasCheckConstraint("CK_Coupons_DiscountKind_Valid", "[DiscountKind] IN ('FixedAmount', 'Percentage')");
            table.HasCheckConstraint("CK_Coupons_Percentage_Range", "[DiscountKind] <> 'Percentage' OR [DiscountValue] <= 100");
            table.HasCheckConstraint("CK_Coupons_ValidityWindow", "[ValidFromUtc] IS NULL OR [ValidUntilUtc] IS NULL OR [ValidUntilUtc] > [ValidFromUtc]");
        });
        coupon.HasKey(item => item.Id);
        coupon.Property(item => item.Code).HasMaxLength(64).IsRequired();
        coupon.Property(item => item.DiscountKind).HasConversion<string>().HasMaxLength(20).IsRequired();
        coupon.Property(item => item.DiscountValue).HasPrecision(18, 2).IsRequired();
        coupon.Property(item => item.ValidFromUtc).HasColumnType("datetimeoffset");
        coupon.Property(item => item.ValidUntilUtc).HasColumnType("datetimeoffset");
        coupon.Property(item => item.MinimumOrderSubtotal).HasPrecision(18, 2).IsRequired();
        coupon.Property(item => item.RedemptionCount).IsRequired();
        coupon.Property(item => item.MaximumRedemptions);
        coupon.Property(item => item.IsActive).IsRequired();
        coupon.Property(item => item.Version).IsConcurrencyToken().IsRequired();
        coupon.HasIndex(item => item.Code).IsUnique().HasDatabaseName("UX_Coupons_Code");
        coupon.HasIndex(item => new { item.IsActive, item.ValidUntilUtc }).HasDatabaseName("IX_Coupons_Active_ValidUntilUtc");

        var couponUsage = modelBuilder.Entity<CouponUsage>();
        couponUsage.ToTable("CouponUsages", table =>
            table.HasCheckConstraint("CK_CouponUsages_DiscountAmount_NonNegative", "[DiscountAmount] >= 0"));
        couponUsage.HasKey(item => item.Id);
        couponUsage.Property(item => item.CodeSnapshot).HasMaxLength(64).IsRequired();
        couponUsage.Property(item => item.DiscountAmount).HasPrecision(18, 2).IsRequired();
        couponUsage.Property(item => item.UsedAtUtc).HasColumnType("datetimeoffset").IsRequired();
        couponUsage.Property(item => item.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        couponUsage.Property(item => item.ReleasedAtUtc).HasColumnType("datetimeoffset");
        couponUsage.HasIndex(item => item.OrderId).IsUnique().HasDatabaseName("UX_CouponUsages_OrderId");
        couponUsage.HasIndex(item => new { item.CouponId, item.UsedAtUtc }).HasDatabaseName("IX_CouponUsages_Coupon_UsedAtUtc");
        couponUsage.HasOne<Coupon>().WithMany().HasForeignKey(item => item.CouponId).OnDelete(DeleteBehavior.Restrict);
        couponUsage.HasOne<Order>().WithMany().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Restrict);
        couponUsage.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);

        var verification = modelBuilder.Entity<EmailVerificationToken>();
        verification.ToTable("EmailVerificationTokens");
        verification.HasKey(token => token.Id);
        verification.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
        verification.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("UX_EmailVerificationTokens_TokenHash");
        verification.HasOne<UserAccount>().WithMany().HasForeignKey(token => token.UserAccountId).OnDelete(DeleteBehavior.Cascade);
    }
}


