namespace InventoryApi.Models;


public sealed record ReserveStockResponse(
    string ProductId,
    int ReservedQuantity,
    int RemainingQuantity);
