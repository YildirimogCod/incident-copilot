using System.ComponentModel.DataAnnotations;
using InventoryApi.Chaos;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApi.Controllers;

// BEST PRACTICE (Kontrol Düzlemi için Ayrı Giriş DTO'su):
// İstemciden gelen veriyi doğrudan iç `ChaosSettings` tipine bağlamak yerine ayrı bir istek kontratı kullanıyoruz.
// Gönderilmeyen alanlar varsayılan değerlerini alır (ör. sadece `{ "latencyMs": 3000 }` göndermek diğer arızaları kapatır).
// `[Range(0, int.MaxValue)]` sayesinde negatif `LatencyMs`, `[ApiController]` tarafından aksiyona girmeden `400 Bad Request` ile reddedilir.
public sealed record UpdateChaosRequest(
    [Range(0, int.MaxValue, ErrorMessage = "LatencyMs değeri 0 veya daha büyük olmalıdır.")]
    int LatencyMs = 0,
    bool ForceError500 = false,
    bool SimulateDbLock = false);

// BEST PRACTICE (Kaos Kontrol Endpoint'leri):
// Bu Controller `/api/chaos` altında çalışır ve `ChaosMiddleware` tarafından her zaman bypass edilir;
// böylece hata kaosu aktifken bile durumu okuyup sıfırlayabiliriz.
[ApiController]
[Route("api/chaos")]
public sealed class ChaosController(
    ChaosState chaosState,
    ILogger<ChaosController> logger) : ControllerBase
{
    // Mevcut kaos ayarlarının anlık görüntüsünü döner.
    [HttpGet]
    [ProducesResponseType(typeof(ChaosSettings), StatusCodes.Status200OK)]
    public ActionResult<ChaosSettings> Get()
    {
        return Ok(chaosState.GetSnapshot());
    }

    // BEST PRACTICE (Denetim İzi / Audit Logging):
    // Kaos ayarlarındaki her değişiklik `LogWarning` ile yapılandırılmış olarak loglanır; bir olay incelemesinde
    // "arıza ne zaman ve hangi ayarla başladı?" sorusunun cevabı loglarda net görünür.
    [HttpPost]
    [ProducesResponseType(typeof(ChaosSettings), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<ChaosSettings> Update([FromBody] UpdateChaosRequest request)
    {
        var updated = chaosState.Update(
            request.LatencyMs,
            request.ForceError500,
            request.SimulateDbLock);

        logger.LogWarning(
            "Chaos ayarları güncellendi. LatencyMs: {LatencyMs}, ForceError500: {ForceError500}, SimulateDbLock: {SimulateDbLock}",
            updated.LatencyMs,
            updated.ForceError500,
            updated.SimulateDbLock);

        return Ok(updated);
    }

    // Tüm kaos ayarlarını sıfırlar ve servisi normal çalışmaya döndürür.
    [HttpDelete]
    [ProducesResponseType(typeof(ChaosSettings), StatusCodes.Status200OK)]
    public ActionResult<ChaosSettings> Reset()
    {
        var reset = chaosState.Reset();

        logger.LogInformation("Chaos ayarları sıfırlandı.");

        return Ok(reset);
    }
}
