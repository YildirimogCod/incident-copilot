using OrderApi.Models;

namespace OrderApi.Services;

// BEST PRACTICE (Dependency Inversion & Soyutlama):
// Controller'ı bellek içi depoya sıkı bağlamamak için `IOrderStore` arayüzü tanımlanır;
// ileride veritabanı implementasyonuna geçildiğinde `OrdersController` değişmeden kalır.
public interface IOrderStore
{
    Order Add(Order order);

    Order? GetById(Guid id);

    IReadOnlyCollection<Order> GetAll();
}
