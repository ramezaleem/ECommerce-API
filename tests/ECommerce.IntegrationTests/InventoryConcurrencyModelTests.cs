using ECommerce.Domain.Catalog;
using ECommerce.Domain.Inventory;
using ECommerce.Domain.Orders;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ECommerce.IntegrationTests;

public sealed class InventoryConcurrencyModelTests
{
    [Fact]
    public void SqlServer_model_contains_atomic_stock_and_audit_concurrency_guards()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=InventoryConcurrencyModel;Trusted_Connection=True")
            .Options;
        using var db = new ApplicationDbContext(options);
        var model = db.GetService<IDesignTimeModel>().Model;

        var product = model.FindEntityType(typeof(Product))!;
        var order = model.FindEntityType(typeof(Order))!;
        var inventoryTransaction = model.FindEntityType(typeof(InventoryTransaction))!;

        Assert.True(product.FindProperty(nameof(Product.Version))!.IsConcurrencyToken);
        Assert.Contains(product.GetCheckConstraints(), constraint =>
            constraint.Name == "CK_Products_StockQuantity_NonNegative");
        Assert.True(order.FindProperty(nameof(Order.Version))!.IsConcurrencyToken);
        Assert.Contains(inventoryTransaction.GetIndexes(), index =>
            index.IsUnique && index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(InventoryTransaction.OrderId), nameof(InventoryTransaction.ProductId), nameof(InventoryTransaction.Reason), nameof(InventoryTransaction.ReturnRequestId)]));
        Assert.Contains(inventoryTransaction.GetCheckConstraints(), constraint =>
            constraint.Name == "CK_InventoryTransactions_ReturnRequest_Reason");
    }
}
