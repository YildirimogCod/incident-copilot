namespace InventoryApi.Models;


public sealed record InventoryItem(
    string ProductId,
    string ProductName,
    int AvailableQuantity);
