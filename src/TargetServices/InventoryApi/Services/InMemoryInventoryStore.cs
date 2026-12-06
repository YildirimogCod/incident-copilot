using InventoryApi.Models;

namespace InventoryApi.Services;


public sealed class InMemoryInventoryStore : IInventoryStore
{

    private readonly Lock _syncRoot = new();

    private readonly Dictionary<string, InventoryItem> _items = new(StringComparer.OrdinalIgnoreCase);


    public InMemoryInventoryStore()
    {
        SeedItem(new InventoryItem("PROD-001", "Mechanical Keyboard", 50));
        SeedItem(new InventoryItem("PROD-002", "USB-C Hub", 25));
        SeedItem(new InventoryItem("PROD-003", "4K OLED Monitor", 2));
    }

    private void SeedItem(InventoryItem item)
    {
        _items[item.ProductId] = item;
    }

    public IReadOnlyCollection<InventoryItem> GetAll()
    {
        lock (_syncRoot)
        {
            return _items.Values
                .OrderBy(item => item.ProductId, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }

    public InventoryItem? GetByProductId(string productId)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            return null;
        }

        lock (_syncRoot)
        {
            return _items.TryGetValue(productId.Trim(), out var item)
                ? item
                : null;
        }
    }



    public ReserveStockResult TryReserve(string productId, int quantity)
    {

        if (string.IsNullOrWhiteSpace(productId) || quantity <= 0)
        {
            return new ReserveStockResult(
                Status: ReserveStockStatus.InvalidRequest,
                ErrorMessage: "ProductId boş olamaz ve Quantity değeri 0'dan büyük olmalıdır.");
        }

        var normalizedProductId = productId.Trim();

        lock (_syncRoot)
        {
            if (!_items.TryGetValue(normalizedProductId, out var existingItem))
            {
                return new ReserveStockResult(
                    Status: ReserveStockStatus.ProductNotFound,
                    ErrorMessage: $"'{normalizedProductId}' kimlikli ürün bulunamadı.");
            }

            if (existingItem.AvailableQuantity < quantity)
            {
                return new ReserveStockResult(
                    Status: ReserveStockStatus.InsufficientStock,
                    AvailableQuantity: existingItem.AvailableQuantity,
                    ErrorMessage: $"'{existingItem.ProductId}' ürünü için yeterli stok yok. Mevcut: {existingItem.AvailableQuantity}, İstenen: {quantity}.");
            }

            var remainingQuantity = existingItem.AvailableQuantity - quantity;


            var updatedItem = existingItem with { AvailableQuantity = remainingQuantity };
            _items[normalizedProductId] = updatedItem;

            return new ReserveStockResult(
                Status: ReserveStockStatus.Success,
                Response: new ReserveStockResponse(
                    ProductId: updatedItem.ProductId,
                    ReservedQuantity: quantity,
                    RemainingQuantity: remainingQuantity));
        }
    }
}
