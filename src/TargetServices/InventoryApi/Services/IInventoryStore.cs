using InventoryApi.Models;

namespace InventoryApi.Services;


public interface IInventoryStore
{

    IReadOnlyCollection<InventoryItem> GetAll();


    InventoryItem? GetByProductId(string productId);


    ReserveStockResult TryReserve(string productId, int quantity);
}
