using System.Collections.Concurrent;
using OrderApi.Models;

namespace OrderApi.Services;

// BEST PRACTICE (DI Yaşam Döngüsü - Singleton):
// Siparişler uygulama belleğinde tutulduğu için `Program.cs`'te `AddSingleton` ile kaydedilmelidir;
// aksi halde her istekte sipariş geçmişi sıfırlanır.
//
// BEST PRACTICE (`ConcurrentDictionary` vs `Lock`):
// `InventoryApi`'de "stok >= miktar kontrolü + stok düşme" iki adımlı atomik işlem olduğu için `Lock` gerekiyordu.
// `OrderApi`'de ise her sipariş benzersiz `Guid` ile eklenir; çok adımlı bir yarış durumu (race condition) yoktur.
// Bu nedenle `ConcurrentDictionary<Guid, Order>` lock yazmadan hem daha sade hem de thread-safe bir çözüm sunar.
public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public Order Add(Order order)
    {
        _orders[order.Id] = order;
        return order;
    }

    public Order? GetById(Guid id)
    {
        return _orders.TryGetValue(id, out var order) ? order : null;
    }

    // BEST PRACTICE (Anlık Görüntü & Deterministik Sıralama):
    // `.Values` üzerinde `.OrderByDescending(...).ToArray()` ile yeni bir dizi kopyası döndürülerek
    // dışarıya deterministik (en yeni sipariş üstte) ve güvenli bir snapshot verilir.
    public IReadOnlyCollection<Order> GetAll()
    {
        return _orders.Values
            .OrderByDescending(order => order.CreatedAtUtc)
            .ToArray();
    }
}
