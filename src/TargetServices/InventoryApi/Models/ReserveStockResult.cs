namespace InventoryApi.Models;


public enum ReserveStockStatus
{
    Success = 0,
    InvalidRequest = 1,
    ProductNotFound = 2,
    InsufficientStock = 3
}

public sealed record ReserveStockResult(
    ReserveStockStatus Status,
    ReserveStockResponse? Response = null,
    int? AvailableQuantity = null,
    string? ErrorMessage = null);
