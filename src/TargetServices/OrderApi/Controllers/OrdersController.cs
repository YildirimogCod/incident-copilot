using Microsoft.AspNetCore.Mvc;
using OrderApi.Clients;
using OrderApi.Models;
using OrderApi.Services;

namespace OrderApi.Controllers;

// BEST PRACTICE (`[ApiController]` & İnce / Thin Controller):
// Controller yalnızca gelen isteği yönlendirir, iş sonucunu (`InventoryReservationResult`) uygun HTTP
// durum koduna (201, 400, 404, 409, 503) eşler ve sipariş kaydını tetikler; HTTP istemci veya
// ağ istisnası detaylarını bilmez.
[ApiController]
[Route("api/orders")]
public sealed class OrdersController(
    IOrderStore orderStore,
    IInventoryClient inventoryClient,
    ILogger<OrdersController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<Order>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyCollection<Order>> GetAll()
    {
        return Ok(orderStore.GetAll());
    }

    // BEST PRACTICE (Route Constraint `{id:guid}`):
    // `{id:guid}` kısıtı sayesinde geçersiz GUID formatındaki URL'ler aksiyona girmeden doğrudan 404 döner.
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Order), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<Order> GetById(Guid id)
    {
        var order = orderStore.GetById(id);
        if (order is null)
        {
            return Problem(
                title: "Sipariş bulunamadı",
                detail: $"'{id}' kimlikli sipariş bulunamadı.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(order);
    }

    // BEST PRACTICE (Durum Kodu Eşlemesi & `CreatedAtAction`):
    // Yeni bir kaynak (`Order`) oluşturulduğunda 200 yerine `201 Created` dönmek ve `Location` başlığında
    // kaynağın okunabileceği adresi (`GET /api/orders/{id}`) vermek REST standartlarının temelidir.
    [HttpPost]
    [ProducesResponseType(typeof(Order), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<Order>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedProductId = request.ProductId.Trim();

        var reservation = await inventoryClient.ReserveStockAsync(
            normalizedProductId,
            request.Quantity,
            cancellationToken);

        switch (reservation.Status)
        {
            case InventoryReservationStatus.Success:
                var order = new Order(
                    Id: Guid.NewGuid(),
                    ProductId: normalizedProductId,
                    Quantity: request.Quantity,
                    Status: "Confirmed",
                    CreatedAtUtc: DateTime.UtcNow);

                orderStore.Add(order);

                logger.LogInformation(
                    "Sipariş oluşturuldu. OrderId: {OrderId}, ProductId: {ProductId}, Quantity: {Quantity}, RemainingStock: {RemainingStock}",
                    order.Id,
                    order.ProductId,
                    order.Quantity,
                    reservation.RemainingStock);

                return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);

            case InventoryReservationStatus.InvalidRequest:
                return Problem(
                    title: "Geçersiz sipariş isteği",
                    detail: reservation.ErrorMessage,
                    statusCode: StatusCodes.Status400BadRequest);

            case InventoryReservationStatus.NotFound:
                return Problem(
                    title: "Ürün bulunamadı",
                    detail: reservation.ErrorMessage,
                    statusCode: StatusCodes.Status404NotFound);

            case InventoryReservationStatus.InsufficientStock:
                return Problem(
                    title: "Yetersiz stok",
                    detail: reservation.ErrorMessage,
                    statusCode: StatusCodes.Status409Conflict);

            case InventoryReservationStatus.ServiceUnavailable:
                // BEST PRACTICE (Dependency Failure -> 503 Service Unavailable):
                // Bağımlı mikroservis (InventoryApi) kapalıysa veya timeout'a düştüyse 500 Internal Server Error
                // yerine 503 Service Unavailable dönmek, hatanın geçici bir alt servis kesintisinden kaynaklandığını bildirir.
                return Problem(
                    title: "Stok servisi kullanılamıyor",
                    detail: reservation.ErrorMessage,
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            default:
                return Problem(
                    title: "Beklenmeyen sipariş durumu",
                    statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
