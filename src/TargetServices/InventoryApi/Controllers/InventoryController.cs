using InventoryApi.Models;
using InventoryApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApi.Controllers;


[ApiController]
[Route("api/inventory")]
public sealed class InventoryController(
    IInventoryStore inventoryStore,
    ILogger<InventoryController> logger) : ControllerBase
{

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<InventoryItem>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyCollection<InventoryItem>> GetAll()
    {
        var items = inventoryStore.GetAll();
        return Ok(items);
    }

    [HttpGet("{productId}")]
    [ProducesResponseType(typeof(InventoryItem), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<InventoryItem> GetByProductId(string productId)
    {
        var item = inventoryStore.GetByProductId(productId);
        if (item is null)
        {

            logger.LogWarning("Stok sorgusunda ürün bulunamadı: {ProductId}", productId);

            return Problem(
                title: "Ürün bulunamadı",
                detail: $"'{productId}' kimlikli ürün envanterde kayıtlı değil.",
                statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(item);
    }

    [HttpPost("reserve")]
    [ProducesResponseType(typeof(ReserveStockResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<ReserveStockResponse> Reserve([FromBody] ReserveStockRequest request)
    {
        var result = inventoryStore.TryReserve(request.ProductId, request.Quantity);

        switch (result.Status)
        {
            case ReserveStockStatus.Success:
                logger.LogInformation(
                    "Stok rezerve edildi. ProductId: {ProductId}, ReservedQuantity: {ReservedQuantity}, RemainingQuantity: {RemainingQuantity}",
                    result.Response!.ProductId,
                    result.Response.ReservedQuantity,
                    result.Response.RemainingQuantity);
                return Ok(result.Response);

            case ReserveStockStatus.InvalidRequest:
                logger.LogWarning(
                    "Geçersiz stok rezervasyon isteği. ProductId: {ProductId}, Quantity: {Quantity}",
                    request.ProductId,
                    request.Quantity);
                return Problem(
                    title: "Geçersiz stok rezervasyon isteği",
                    detail: result.ErrorMessage,
                    statusCode: StatusCodes.Status400BadRequest);

            case ReserveStockStatus.ProductNotFound:
                logger.LogWarning(
                    "Rezervasyon için ürün bulunamadı. ProductId: {ProductId}, Quantity: {Quantity}",
                    request.ProductId,
                    request.Quantity);
                return Problem(
                    title: "Ürün bulunamadı",
                    detail: result.ErrorMessage,
                    statusCode: StatusCodes.Status404NotFound);

            case ReserveStockStatus.InsufficientStock:
                logger.LogWarning(
                    "Yetersiz stok nedeniyle rezervasyon reddedildi. ProductId: {ProductId}, RequestedQuantity: {RequestedQuantity}, AvailableQuantity: {AvailableQuantity}",
                    request.ProductId,
                    request.Quantity,
                    result.AvailableQuantity);
                return Problem(
                    title: "Yetersiz stok",
                    detail: result.ErrorMessage,
                    statusCode: StatusCodes.Status409Conflict);

            default:
                return Problem(
                    title: "Beklenmeyen rezervasyon durumu",
                    statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
