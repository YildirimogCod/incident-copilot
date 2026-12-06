using System.ComponentModel.DataAnnotations;

namespace OrderApi.Models;

// BEST PRACTICE (Immutable Sipariş Kaydı):
// Sipariş oluşturulduktan sonra yanlışlıkla mutasyona uğramasını engellemek ve ConcurrentDictionary içinde
// thread-safe paylaşım sağlamak için `sealed record` kullanılır. Zaman damgası her zaman UTC tutulur.
public sealed record Order(
    Guid Id,
    string ProductId,
    int Quantity,
    string Status,
    DateTime CreatedAtUtc);

// BEST PRACTICE (Giriş DTO'su & Declarative Validation):
// İstemciden gelen veriyi doğrudan domain modeline (`Order`) bağlamıyoruz; `Id`, `Status`, `CreatedAtUtc`
// gibi sunucu tarafından belirlenmesi gereken alanların dışarıdan manipüle edilmesini (over-posting) önleriz.
// `[ApiController]` sayesinde geçersiz istekler aksiyona girmeden `400 Bad Request` ile reddedilir.
public sealed record CreateOrderRequest(
    [Required(AllowEmptyStrings = false, ErrorMessage = "ProductId alanı zorunludur.")]
    string ProductId,

    [Range(1, int.MaxValue, ErrorMessage = "Quantity değeri en az 1 olmalıdır.")]
    int Quantity);

// BEST PRACTICE (HTTP Detaylarından İzolasyon - Sonuç Enum'ı):
// `InventoryClient`'ın Controller'a ham `HttpResponseMessage` veya HTTP durum kodu döndürmesi,
// iş katmanını ağ/protokol ayrıntılarına sıkıca bağlar (tight coupling).
// Bunun yerine durumu net bir domain enum'ı ile ifade etmek Controller'ı temiz ve test edilebilir kılar.
public enum InventoryReservationStatus
{
    Success = 0,
    InvalidRequest = 1,
    NotFound = 2,
    InsufficientStock = 3,
    ServiceUnavailable = 4
}

// BEST PRACTICE (İç Sözleşme / Internal Contract):
// `InventoryClient` ile `OrdersController` arasında taşınan sonuç kontratı.
public sealed record InventoryReservationResult(
    InventoryReservationStatus Status,
    int? RemainingStock = null,
    string? ErrorMessage = null);
