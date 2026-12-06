using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using OrderApi.Models;

namespace OrderApi.Clients;

// BEST PRACTICE (Typed HttpClient & IHttpClientFactory Yönetimi):
// Doğrudan `new HttpClient()` oluşturmak soket tükenmesine (socket exhaustion) ve DNS değişikliklerinin
// algılanamamasına yol açar. `AddHttpClient<IInventoryClient, InventoryClient>(...)` ile kaydedilen
// Typed HttpClient ise `HttpMessageHandler` havuzunu (pooling) ve yaşam döngüsünü otomatik yönetir.
public sealed class InventoryClient(
    HttpClient httpClient,
    ILogger<InventoryClient> logger) : IInventoryClient
{
    // BEST PRACTICE (Anti-Corruption Layer / Özel Wire DTO'ları):
    // InventoryApi ile konuşulan JSON kontratları `private sealed record` olarak istemci içinde tutulur;
    // böylece uzak servisin JSON şeması OrderApi'nin domain modellerine sızmaz.
    private sealed record ReserveStockHttpRequest(string ProductId, int Quantity);

    private sealed record ReserveStockHttpResponse(
        string ProductId,
        int ReservedQuantity,
        int RemainingQuantity);

    public async Task<InventoryReservationResult> ReserveStockAsync(
        string productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "api/inventory/reserve",
                new ReserveStockHttpRequest(productId, quantity),
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<ReserveStockHttpResponse>(
                    cancellationToken: cancellationToken);

                return new InventoryReservationResult(
                    Status: InventoryReservationStatus.Success,
                    RemainingStock: payload?.RemainingQuantity);
            }

            var detail = await TryReadProblemDetailAsync(response, cancellationToken);

            switch (response.StatusCode)
            {
                case HttpStatusCode.BadRequest:
                    return new InventoryReservationResult(
                        Status: InventoryReservationStatus.InvalidRequest,
                        ErrorMessage: detail ?? "Geçersiz stok rezervasyon isteği.");

                case HttpStatusCode.NotFound:
                    return new InventoryReservationResult(
                        Status: InventoryReservationStatus.NotFound,
                        ErrorMessage: detail ?? $"'{productId}' kimlikli ürün bulunamadı.");

                case HttpStatusCode.Conflict:
                    return new InventoryReservationResult(
                        Status: InventoryReservationStatus.InsufficientStock,
                        ErrorMessage: detail ?? $"'{productId}' ürünü için yeterli stok yok.");

                default:
                    // Beklenmeyen 5xx veya diğer HTTP hatalarını gözlemleyebilmek için structured log bırakılır.
                    logger.LogError(
                        "InventoryApi beklenmeyen bir HTTP durum kodu döndü. StatusCode: {StatusCode}, ProductId: {ProductId}, Quantity: {Quantity}, Detail: {Detail}",
                        (int)response.StatusCode,
                        productId,
                        quantity,
                        detail);

                    return new InventoryReservationResult(
                        Status: InventoryReservationStatus.ServiceUnavailable,
                        ErrorMessage: "Stok servisi şu anda yanıt veremiyor.");
            }
        }
        catch (HttpRequestException ex)
        {
            // BEST PRACTICE (Ağ / Bağlantı Hatası Yakalama):
            // InventoryApi kapalıysa veya ağ erişilemiyorsa `HttpRequestException` fırlatılır.
            // Ham istisnayı istemciye sızdırmak yerine structured log yazılır ve `ServiceUnavailable` dönülür.
            logger.LogError(
                ex,
                "InventoryApi servisine bağlanılamadı. ProductId: {ProductId}, Quantity: {Quantity}",
                productId,
                quantity);

            return new InventoryReservationResult(
                Status: InventoryReservationStatus.ServiceUnavailable,
                ErrorMessage: "Stok servisine ulaşılamıyor. Lütfen daha sonra tekrar deneyin.");
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // BEST PRACTICE (Timeout vs İstemci İptali Ayrımı):
            // Hem `HttpClient.Timeout` dolduğunda hem de çağıran istemci bağlantıyı kestiğinde `TaskCanceledException` fırlatılır.
            // `!cancellationToken.IsCancellationRequested` filtresi ile yalnızca HttpClient zaman aşımını yakalar,
            // kullanıcının isteği yarıda kesmesini yanlışlıkla "servis çöktü (503)" olarak loglamayız.
            logger.LogError(
                ex,
                "InventoryApi stok rezervasyon isteği zaman aşımına uğradı ({TimeoutSeconds} sn). ProductId: {ProductId}, Quantity: {Quantity}",
                httpClient.Timeout.TotalSeconds,
                productId,
                quantity);

            return new InventoryReservationResult(
                Status: InventoryReservationStatus.ServiceUnavailable,
                ErrorMessage: "Stok servisi zaman aşımına uğradı. Lütfen daha sonra tekrar deneyin.");
        }
    }

    private static async Task<string?> TryReadProblemDetailAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
                cancellationToken: cancellationToken);
            return problem?.Detail ?? problem?.Title;
        }
        catch
        {
            return null;
        }
    }
}
