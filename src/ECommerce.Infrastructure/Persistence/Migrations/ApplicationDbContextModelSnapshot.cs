using ECommerce.Infrastructure.Persistence;
using ECommerce.Domain.Orders;
using ECommerce.Domain.Inventory;
using ECommerce.Domain.Coupons;
using ECommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
public partial class ApplicationDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.31").HasAnnotation("Relational:MaxIdentifierLength", 128);

        modelBuilder.Entity("ECommerce.Domain.Customers.WishlistItem", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("AddedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("UserAccountId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("Version").IsConcurrencyToken().HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("ProductId");
            entity.HasIndex("UserAccountId", "AddedAtUtc");
            entity.HasIndex("UserAccountId", "ProductId").IsUnique().HasDatabaseName("UX_WishlistItems_User_Product");
            entity.HasOne("ECommerce.Domain.Catalog.Product", null).WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserAccountId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.ToTable("WishlistItems");
        });
        modelBuilder.Entity("ECommerce.Domain.Orders.Order", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("DecidedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("DecisionNote").HasMaxLength(1000).HasColumnType("nvarchar(1000)");
            entity.Property<Guid?>("DecidedByUserId").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("Discount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<decimal>("ServiceCharge").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<decimal>("Shipping").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<string>("ShippingAddressLine1").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.Property<string>("ShippingAddressLine2").HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.Property<string>("ShippingCity").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            entity.Property<string>("ShippingCountryCode").IsRequired().HasMaxLength(2).HasColumnType("nvarchar(2)");
            entity.Property<string>("ShippingPhoneNumber").IsRequired().HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.Property<string>("ShippingPostalCode").IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            entity.Property<string>("ShippingRecipientName").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            entity.Property<string>("ShippingStateOrProvince").HasMaxLength(100).HasColumnType("nvarchar(100)");
            entity.Property<OrderStatus>("Status").HasConversion<string>().IsRequired().HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.Property<decimal>("Subtotal").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<decimal>("Tax").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<decimal>("Total").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("UserAccountId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("Status", "CreatedAtUtc").HasDatabaseName("IX_Orders_Status_CreatedAtUtc");
            entity.HasIndex("UserAccountId", "CreatedAtUtc").HasDatabaseName("IX_Orders_User_CreatedAtUtc");
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserAccountId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.ToTable("Orders");
        });
        modelBuilder.Entity("ECommerce.Domain.Orders.OrderItem", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<decimal>("LineTotal").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            entity.Property<string>("ProductName").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<int>("Quantity").HasColumnType("int");
            entity.Property<decimal>("UnitPrice").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.HasKey("Id");
            entity.HasAlternateKey("OrderId", "Id").HasName("AK_OrderItems_Order_Id");
            entity.HasIndex("OrderId").HasDatabaseName("IX_OrderItems_OrderId");
            entity.HasOne("ECommerce.Domain.Orders.Order", null).WithMany("Items").HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.ToTable("OrderItems");
        });
        modelBuilder.Entity("ECommerce.Domain.Orders.OrderStatusHistory", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("ChangedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid?>("ChangedByUserId").HasColumnType("uniqueidentifier");
            entity.Property<OrderStatus?>("FromStatus").HasConversion<string>().HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            entity.Property<int>("Sequence").HasColumnType("int");
            entity.Property<OrderStatus>("ToStatus").HasConversion<string>().IsRequired().HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.HasKey("Id");
            entity.HasIndex("OrderId", "ChangedAtUtc").HasDatabaseName("IX_OrderStatusHistory_Order_ChangedAtUtc");
            entity.HasIndex("ChangedByUserId").HasDatabaseName("IX_OrderStatusHistory_ChangedByUserId");
            entity.HasIndex("OrderId", "Sequence").IsUnique().HasDatabaseName("UX_OrderStatusHistory_Order_Sequence");
            entity.HasOne("ECommerce.Domain.Orders.Order", null).WithMany("StatusHistory").HasForeignKey("OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("ChangedByUserId").OnDelete(DeleteBehavior.Restrict);
            entity.ToTable("OrderStatusHistory");
        });
        modelBuilder.Entity("ECommerce.Domain.Inventory.InventoryTransaction", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<Guid>("ActorUserId").HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<Guid?>("ReturnRequestId").HasColumnType("uniqueidentifier");
            entity.Property<int>("QuantityDelta").HasColumnType("int");
            entity.Property<InventoryTransactionReason>("Reason").HasConversion<string>().IsRequired().HasMaxLength(40).HasColumnType("nvarchar(40)");
            entity.HasKey("Id");
            entity.HasIndex("ActorUserId");
            entity.HasIndex("OrderId");
            entity.HasIndex("OrderId", "ProductId", "Reason", "ReturnRequestId").IsUnique().HasDatabaseName("UX_InventoryTransactions_Order_Product_Reason");
            entity.HasIndex("ProductId", "CreatedAtUtc").HasDatabaseName("IX_InventoryTransactions_Product_CreatedAtUtc");
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Orders.Order", null).WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Catalog.Product", null).WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Orders.ReturnRequest", null).WithMany().HasForeignKey("ReturnRequestId").OnDelete(DeleteBehavior.Restrict);
            entity.ToTable("InventoryTransactions", table =>
            {
                table.HasCheckConstraint("CK_InventoryTransactions_QuantityDelta_NonZero", "[QuantityDelta] <> 0");
                table.HasCheckConstraint("CK_InventoryTransactions_ReturnRequest_Reason", "([Reason] = 'ReturnRestock' AND [ReturnRequestId] IS NOT NULL AND [QuantityDelta] > 0) OR ([Reason] <> 'ReturnRestock' AND [ReturnRequestId] IS NULL)");
            });
        });
        modelBuilder.Entity("ECommerce.Domain.Coupons.Coupon", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<string>("Code").IsRequired().HasMaxLength(64).HasColumnType("nvarchar(64)");
            entity.Property<decimal>("DiscountValue").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<CouponDiscountKind>("DiscountKind").HasConversion<string>().IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            entity.Property<bool>("IsActive").HasColumnType("bit");
            entity.Property<int?>("MaximumRedemptions").HasColumnType("int");
            entity.Property<decimal>("MinimumOrderSubtotal").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<int>("RedemptionCount").HasColumnType("int");
            entity.Property<DateTimeOffset?>("ValidFromUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("ValidUntilUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("Version").IsConcurrencyToken().HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("Code").IsUnique().HasDatabaseName("UX_Coupons_Code");
            entity.HasIndex("IsActive", "ValidUntilUtc").HasDatabaseName("IX_Coupons_Active_ValidUntilUtc");
            entity.ToTable("Coupons", table =>
            {
                table.HasCheckConstraint("CK_Coupons_DiscountValue_Positive", "[DiscountValue] > 0");
                table.HasCheckConstraint("CK_Coupons_MinimumSubtotal_NonNegative", "[MinimumOrderSubtotal] >= 0");
                table.HasCheckConstraint("CK_Coupons_RedemptionCounts_NonNegative", "[RedemptionCount] >= 0 AND ([MaximumRedemptions] IS NULL OR [MaximumRedemptions] > 0)");
                table.HasCheckConstraint("CK_Coupons_DiscountKind_Valid", "[DiscountKind] IN ('FixedAmount', 'Percentage')");
                table.HasCheckConstraint("CK_Coupons_Percentage_Range", "[DiscountKind] <> 'Percentage' OR [DiscountValue] <= 100");
                table.HasCheckConstraint("CK_Coupons_ValidityWindow", "[ValidFromUtc] IS NULL OR [ValidUntilUtc] IS NULL OR [ValidUntilUtc] > [ValidFromUtc]");
            });
        });
        modelBuilder.Entity("ECommerce.Domain.Coupons.CouponUsage", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<string>("CodeSnapshot").IsRequired().HasMaxLength(64).HasColumnType("nvarchar(64)");
            entity.Property<Guid>("CouponId").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("DiscountAmount").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<DateTimeOffset?>("ReleasedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            entity.Property<CouponUsageStatus>("Status").HasConversion<string>().IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            entity.Property<DateTimeOffset>("UsedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("UserId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("CouponId", "UsedAtUtc").HasDatabaseName("IX_CouponUsages_Coupon_UsedAtUtc");
            entity.HasIndex("OrderId").IsUnique().HasDatabaseName("UX_CouponUsages_OrderId");
            entity.HasIndex("UserId");
            entity.HasOne("ECommerce.Domain.Coupons.Coupon", null).WithMany().HasForeignKey("CouponId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Orders.Order", null).WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.ToTable("CouponUsages", table => table.HasCheckConstraint("CK_CouponUsages_DiscountAmount_NonNegative", "[DiscountAmount] >= 0"));
        });
        modelBuilder.Entity("ECommerce.Domain.Shopping.ShoppingCart", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("UserAccountId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("UserAccountId").IsUnique().HasDatabaseName("UX_ShoppingCarts_UserAccountId");
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserAccountId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.ToTable("ShoppingCarts");
        });
        modelBuilder.Entity("ECommerce.Domain.Shopping.ShoppingCartItem", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<Guid>("CartId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<int>("Quantity").HasColumnType("int");
            entity.HasKey("Id");
            entity.HasIndex("CartId", "ProductId").IsUnique().HasDatabaseName("UX_ShoppingCartItems_Cart_Product");
            entity.HasIndex("ProductId");
            entity.HasOne("ECommerce.Domain.Shopping.ShoppingCart", null).WithMany().HasForeignKey("CartId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.HasOne("ECommerce.Domain.Catalog.Product", null).WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.ToTable("ShoppingCartItems");
        });
        modelBuilder.Entity("ECommerce.Domain.Catalog.Product", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<Guid>("CategoryId").HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<bool>("IsFeatured").HasColumnType("bit");
            entity.Property<string>("Description").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            entity.Property<bool>("IsActive").HasColumnType("bit");
            entity.Property<string>("Name").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            entity.Property<decimal>("Price").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.Property<string>("Slug").IsRequired().HasMaxLength(160).HasColumnType("nvarchar(160)");
            entity.Property<int>("StockQuantity").HasColumnType("int");
            entity.Property<Guid>("Version").IsConcurrencyToken().HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("CategoryId", "IsActive");
            entity.HasIndex("IsActive", "Price", "Id").HasDatabaseName("IX_Products_Active_Price");
            entity.HasIndex("IsActive", "Name", "Id").HasDatabaseName("IX_Products_Active_Name");
            entity.HasIndex("IsActive", "StockQuantity", "Id").HasDatabaseName("IX_Products_Active_Stock");
            entity.HasIndex("IsActive", "CreatedAtUtc").HasDatabaseName("IX_Products_Active_CreatedAtUtc");
            entity.HasIndex("IsActive", "IsFeatured", "CreatedAtUtc").HasDatabaseName("IX_Products_Active_Featured_CreatedAtUtc");
            entity.HasIndex("Slug").IsUnique().HasDatabaseName("UX_Products_Slug");
            entity.HasOne("ECommerce.Domain.Catalog.Category", null).WithMany().HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_StockQuantity_NonNegative", "[StockQuantity] >= 0");
            });
        });
        modelBuilder.Entity("ECommerce.Domain.Catalog.Category", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<string>("Description").HasMaxLength(500).HasColumnType("nvarchar(500)");
            entity.Property<int>("DisplayOrder").HasColumnType("int");
            entity.Property<bool>("IsActive").HasColumnType("bit");
            entity.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            entity.Property<string>("Slug").IsRequired().HasMaxLength(120).HasColumnType("nvarchar(120)");
            entity.HasKey("Id");
            entity.HasIndex("IsActive", "DisplayOrder");
            entity.HasIndex("Slug").IsUnique().HasDatabaseName("UX_Categories_Slug");
            entity.ToTable("Categories");
        });
        modelBuilder.Entity("ECommerce.Domain.Catalog.ProductReview", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<string>("Comment").HasMaxLength(2000).HasColumnType("nvarchar(2000)");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("ModeratedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("ModerationNote").HasMaxLength(500).HasColumnType("nvarchar(500)");
            entity.Property<ReviewModerationStatus>("ModerationStatus").HasConversion<string>().IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            entity.Property<Guid?>("ModeratorUserId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<int>("Rating").HasColumnType("int");
            entity.Property<Guid>("UserId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("Version").IsConcurrencyToken().HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("OrderId").HasDatabaseName("IX_ProductReviews_OrderId");
            entity.HasIndex("ProductId", "CreatedAtUtc").HasDatabaseName("IX_ProductReviews_Product_CreatedAtUtc");
            entity.HasIndex("ProductId", "ModerationStatus", "Rating").HasDatabaseName("IX_ProductReviews_Product_Status_Rating");
            entity.HasIndex("ModerationStatus", "CreatedAtUtc").HasDatabaseName("IX_ProductReviews_Status_CreatedAtUtc");
            entity.HasIndex("ModeratorUserId");
            entity.HasIndex("UserId", "ProductId").IsUnique().HasDatabaseName("UX_ProductReviews_User_Product");
            entity.HasOne("ECommerce.Domain.Orders.Order", null).WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Catalog.Product", null).WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("ModeratorUserId").OnDelete(DeleteBehavior.Restrict);
            entity.ToTable("ProductReviews", table =>
            {
                table.HasCheckConstraint("CK_ProductReviews_Rating_Range", "[Rating] BETWEEN 1 AND 5");
                table.HasCheckConstraint("CK_ProductReviews_ModerationStatus_Valid", "[ModerationStatus] IN ('Pending', 'Approved', 'Rejected')");
            });
        });
        modelBuilder.Entity("ECommerce.Domain.Orders.ReturnRequest", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("Reason").IsRequired().HasMaxLength(1000).HasColumnType("nvarchar(1000)");
            entity.Property<ReturnRequestStatus>("Status").HasConversion<string>().IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            entity.Property<DateTimeOffset>("UpdatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("UserId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("Version").IsConcurrencyToken().HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasAlternateKey("Id", "OrderId").HasName("AK_ReturnRequests_Id_Order");
            entity.HasIndex("OrderId", "Status", "CreatedAtUtc").HasDatabaseName("IX_ReturnRequests_Order_Status_CreatedAtUtc");
            entity.HasIndex("DecidedByUserId").HasDatabaseName("IX_ReturnRequests_DecidedByUserId");
            entity.HasIndex("UserId", "CreatedAtUtc").HasDatabaseName("IX_ReturnRequests_User_CreatedAtUtc");
            entity.HasOne("ECommerce.Domain.Orders.Order", null).WithMany().HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("DecidedByUserId").OnDelete(DeleteBehavior.Restrict);
            entity.Navigation("Items").UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.ToTable("ReturnRequests", table =>
            {
                table.HasCheckConstraint("CK_ReturnRequests_Status_Valid", "[Status] IN ('Pending', 'Approved', 'Rejected', 'Completed')");
                table.HasCheckConstraint("CK_ReturnRequests_Decision_Fields", "([Status] = 'Pending' AND [DecidedByUserId] IS NULL AND [DecidedAtUtc] IS NULL) OR ([Status] <> 'Pending' AND [DecidedByUserId] IS NOT NULL AND [DecidedAtUtc] IS NOT NULL)");
                table.HasCheckConstraint("CK_ReturnRequests_Rejection_Note", "[Status] <> 'Rejected' OR [DecisionNote] IS NOT NULL");
            });
        });
        modelBuilder.Entity("ECommerce.Domain.Orders.ReturnRequestItem", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<Guid>("OrderItemId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("OrderId").HasColumnType("uniqueidentifier");
            entity.Property<Guid>("ProductId").HasColumnType("uniqueidentifier");
            entity.Property<string>("ProductName").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            entity.Property<int>("Quantity").HasColumnType("int");
            entity.Property<Guid>("ReturnRequestId").HasColumnType("uniqueidentifier");
            entity.Property<decimal>("UnitPrice").HasPrecision(18, 2).HasColumnType("decimal(18,2)");
            entity.HasKey("Id");
            entity.HasIndex("OrderItemId").HasDatabaseName("IX_ReturnRequestItems_OrderItemId");
            entity.HasIndex("OrderId", "OrderItemId").HasDatabaseName("IX_ReturnRequestItems_Order_OrderItem");
            entity.HasIndex("ReturnRequestId", "OrderItemId").IsUnique().HasDatabaseName("UX_ReturnRequestItems_Request_OrderItem");
            entity.HasOne("ECommerce.Domain.Orders.OrderItem", null).WithMany().HasForeignKey("OrderId", "OrderItemId").HasPrincipalKey("OrderId", "Id").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Catalog.Product", null).WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            entity.HasOne("ECommerce.Domain.Orders.ReturnRequest", null).WithMany("Items").HasForeignKey("ReturnRequestId", "OrderId").HasPrincipalKey("Id", "OrderId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.ToTable("ReturnRequestItems", table =>
            {
                table.HasCheckConstraint("CK_ReturnRequestItems_Quantity_Positive", "[Quantity] > 0");
                table.HasCheckConstraint("CK_ReturnRequestItems_UnitPrice_Positive", "[UnitPrice] > 0");
            });
        });
        modelBuilder.Entity("ECommerce.Domain.Payments.SavedPaymentMethod", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<string>("Brand").IsRequired().HasMaxLength(40).HasColumnType("nvarchar(40)");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<int>("ExpiryMonth").HasColumnType("int");
            entity.Property<int>("ExpiryYear").HasColumnType("int");
            entity.Property<string>("Last4").IsRequired().HasMaxLength(4).HasColumnType("nvarchar(4)");
            entity.Property<string>("Provider").IsRequired().HasMaxLength(40).HasColumnType("nvarchar(40)");
            entity.Property<string>("ProviderMethodReference").IsRequired().HasMaxLength(256).HasColumnType("nvarchar(256)");
            entity.Property<Guid>("UserAccountId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("UserAccountId").HasDatabaseName("IX_SavedPaymentMethods_UserAccountId");
            entity.HasIndex("UserAccountId", "Provider", "ProviderMethodReference").IsUnique().HasDatabaseName("UX_SavedPaymentMethods_User_Provider_Reference");
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserAccountId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.ToTable("SavedPaymentMethods");
        });
        modelBuilder.Entity("ECommerce.Domain.Customers.Address", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<string>("AddressLine1").IsRequired().HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.Property<string>("AddressLine2").HasMaxLength(200).HasColumnType("nvarchar(200)");
            entity.Property<string>("City").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            entity.Property<string>("CountryCode").IsRequired().HasMaxLength(2).HasColumnType("nvarchar(2)");
            entity.Property<string>("PhoneNumber").IsRequired().HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.Property<string>("PostalCode").IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            entity.Property<string>("RecipientName").IsRequired().HasMaxLength(150).HasColumnType("nvarchar(150)");
            entity.Property<string>("StateOrProvince").HasMaxLength(100).HasColumnType("nvarchar(100)");
            entity.Property<Guid>("UserAccountId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id"); entity.HasIndex("UserAccountId").HasDatabaseName("IX_Addresses_UserAccountId");
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserAccountId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.ToTable("Addresses");
        });
        modelBuilder.Entity("ECommerce.Domain.Identity.UserAccount", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("EmailVerifiedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("Email").IsRequired().HasMaxLength(320).HasColumnType("nvarchar(320)");
            entity.Property<string>("DisplayName").HasMaxLength(100).HasColumnType("nvarchar(100)");
            entity.Property<string>("PhoneNumber").HasMaxLength(32).HasColumnType("nvarchar(32)");
            entity.Property<string>("NormalizedEmail").IsRequired().HasMaxLength(320).HasColumnType("nvarchar(320)");
            entity.Property<string>("PasswordHash").IsRequired().HasMaxLength(512).HasColumnType("nvarchar(512)");
            entity.HasKey("Id");
            entity.HasIndex("NormalizedEmail").IsUnique().HasDatabaseName("UX_UserAccounts_NormalizedEmail");
            entity.ToTable("UserAccounts");
        });

        modelBuilder.Entity("ECommerce.Domain.Identity.RefreshToken", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("EmailVerifiedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset>("ExpiresAtUtc").HasColumnType("datetimeoffset");
            entity.Property<Guid>("FamilyId").HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset?>("RevokedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("ReplacedByTokenHash").HasMaxLength(64).HasColumnType("nvarchar(64)");
            entity.Property<string>("TokenHash").IsRequired().HasMaxLength(64).HasColumnType("nvarchar(64)");
            entity.Property<Guid>("UserAccountId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id");
            entity.HasIndex("FamilyId", "RevokedAtUtc");
            entity.HasIndex("TokenHash").IsUnique().HasDatabaseName("UX_RefreshTokens_TokenHash");
            entity.HasIndex("UserAccountId");
            entity.ToTable("RefreshTokens");
        });
        modelBuilder.Entity("ECommerce.Domain.Identity.EmailVerificationToken", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uniqueidentifier");
            entity.Property<DateTimeOffset>("CreatedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset>("ExpiresAtUtc").HasColumnType("datetimeoffset");
            entity.Property<DateTimeOffset?>("ConsumedAtUtc").HasColumnType("datetimeoffset");
            entity.Property<string>("TokenHash").IsRequired().HasMaxLength(64).HasColumnType("nvarchar(64)");
            entity.Property<Guid>("UserAccountId").HasColumnType("uniqueidentifier");
            entity.HasKey("Id"); entity.HasIndex("TokenHash").IsUnique().HasDatabaseName("UX_EmailVerificationTokens_TokenHash"); entity.HasIndex("UserAccountId");
            entity.HasOne("ECommerce.Domain.Identity.UserAccount", null).WithMany().HasForeignKey("UserAccountId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.ToTable("EmailVerificationTokens");
        });
        modelBuilder.Entity("ECommerce.Domain.Orders.Order", entity =>
        {
            entity.Navigation("Items").UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation("StatusHistory").UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}


