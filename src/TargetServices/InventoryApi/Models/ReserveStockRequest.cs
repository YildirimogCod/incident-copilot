using System.ComponentModel.DataAnnotations;

namespace InventoryApi.Models;

public sealed record ReserveStockRequest(

    [Required(AllowEmptyStrings = false, ErrorMessage = "ProductId alanı zorunludur.")]
    string ProductId,

    [Range(1, int.MaxValue, ErrorMessage = "Quantity değeri en az 1 olmalıdır.")]
    int Quantity);
