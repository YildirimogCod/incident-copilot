using InventoryApi.Models;
using InventoryApi.Services;

namespace InventoryApi.Tests;

public sealed class InMemoryInventoryStoreTests
{
    [Fact]
    public void TryReserve_WhenStockIsSufficient_SucceedsAndDecreasesRemainingStock()
    {
        // Arrange
        var store = new InMemoryInventoryStore();

        // Act
        var result = store.TryReserve("PROD-003", 1);

        // Assert
        Assert.Equal(ReserveStockStatus.Success, result.Status);
        Assert.NotNull(result.Response);
        Assert.Equal("PROD-003", result.Response.ProductId);
        Assert.Equal(1, result.Response.ReservedQuantity);
        Assert.Equal(1, result.Response.RemainingQuantity);

        var updatedItem = store.GetByProductId("PROD-003");
        Assert.NotNull(updatedItem);
        Assert.Equal(1, updatedItem.AvailableQuantity);
    }

    [Fact]
    public void TryReserve_WhenStockIsInsufficient_ReturnsInsufficientStockAndDoesNotChangeStock()
    {
        // Arrange
        var store = new InMemoryInventoryStore();

        // Act
        var result = store.TryReserve("PROD-003", 5);

        // Assert
        Assert.Equal(ReserveStockStatus.InsufficientStock, result.Status);
        Assert.Null(result.Response);
        Assert.Equal(2, result.AvailableQuantity);

        var currentItem = store.GetByProductId("PROD-003");
        Assert.NotNull(currentItem);
        Assert.Equal(2, currentItem.AvailableQuantity);
    }

    [Fact]
    public void TryReserve_WhenProductDoesNotExist_ReturnsProductNotFound()
    {
        // Arrange
        var store = new InMemoryInventoryStore();

        // Act
        var result = store.TryReserve("PROD-999", 1);

        // Assert
        Assert.Equal(ReserveStockStatus.ProductNotFound, result.Status);
        Assert.Null(result.Response);
    }
}
