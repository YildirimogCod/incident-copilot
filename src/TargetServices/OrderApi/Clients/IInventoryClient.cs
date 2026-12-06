using OrderApi.Models;

namespace OrderApi.Clients;

// BEST PRACTICE (Typed HttpClient Arayüzü):
// Dış servis çağrısını arayüz arkasına almak, hem Controller'ı HTTP iletişiminden soyutlar
// hem de birim testlerde gerçek ağ çağrısı yapmadan InventoryApi davranışını (409, 404, 503) simüle etmeyi sağlar.
public interface IInventoryClient
{
    Task<InventoryReservationResult> ReserveStockAsync(
        string productId,
        int quantity,
        CancellationToken cancellationToken = default);
}
