using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApi.Chaos;

// BEST PRACTICE (Middleware Tabanlı Fault Injection):
// Kaos enjeksiyonunu Controller iş mantığının dışına alıp ASP.NET Core Middleware pipeline'ına taşımak,
// `InventoryController` ve `InMemoryInventoryStore` koduna hiç dokunmadan (Open/Closed Principle)
// gerçekçi gecikme, veritabanı kilitlenmesi ve 500 hataları üretmemizi sağlar.
public sealed class ChaosMiddleware(
    RequestDelegate next,
    ChaosState chaosState,
    ILogger<ChaosMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // BEST PRACTICE (Kontrol Düzlemi & Sağlık Probu Bypass):
        // `/api/chaos` (kaosu kapatmak için) ve `/health` (health check durumunu kendi altyapısının yönetmesi için)
        // yolları her koşulda bypass edilir; aksi halde aktif kaos varken kaosu sıfırlamak bile mümkün olmaz.
        if (context.Request.Path.StartsWithSegments("/api/chaos", StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var snapshot = chaosState.GetSnapshot();
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        var path = context.Request.Path.Value ?? string.Empty;

        // BEST PRACTICE (İptal Belirteci / CancellationToken İletimi):
        // `Task.Delay` çağrısına `context.RequestAborted` geçilmesi, istemci (ör. OrderApi 5 sn timeout'a düştüğünde)
        // bağlantıyı kapattığında sunucu tarafındaki beklemenin de anında iptal edilmesini sağlar.
        if (snapshot.LatencyMs > 0)
        {
            logger.LogWarning(
                "Chaos gecikmesi uygulanıyor. LatencyMs: {LatencyMs}, TraceId: {TraceId}, Path: {Path}",
                snapshot.LatencyMs,
                traceId,
                path);

            await Task.Delay(snapshot.LatencyMs, context.RequestAborted);
        }

        if (snapshot.SimulateDbLock)
        {
            await WriteChaosErrorAsync(
                context: context,
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Database Lock / Deadlock Simülasyonu",
                detail: "Veritabanı kilidi nedeniyle stok işlemi geçici olarak gerçekleştirilemiyor.",
                chaosScenario: "DbDeadlock",
                errorCode: "ERR-DB-DEADLOCK",
                traceId: traceId,
                path: path);
            return;
        }

        if (snapshot.ForceError500)
        {
            await WriteChaosErrorAsync(
                context: context,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Simüle Edilmiş Sunucu Hatası",
                detail: "Chaos yapılandırması nedeniyle beklenmeyen bir sunucu hatası (HTTP 500) üretildi.",
                chaosScenario: "ForceError500",
                errorCode: "ERR-INV-500",
                traceId: traceId,
                path: path);
            return;
        }

        await next(context);
    }

    // BEST PRACTICE (Tekrarı Önleme & Standart RFC 9457 ProblemDetails):
    // Her iki arıza senaryosu da yapılandırılmış hata logu (`TraceId`, `Path`, `ChaosScenario`, `ErrorCode`)
    // bırakır ve standart `application/problem+json` yanıtı üretir.
    private async Task WriteChaosErrorAsync(
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        string chaosScenario,
        string errorCode,
        string traceId,
        string path)
    {
        logger.LogError(
            "Chaos arızası tetiklendi. TraceId: {TraceId}, Path: {Path}, ChaosScenario: {ChaosScenario}, ErrorCode: {ErrorCode}",
            traceId,
            path,
            chaosScenario,
            errorCode);

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = path
        };
        problem.Extensions["traceId"] = traceId;
        problem.Extensions["chaosScenario"] = chaosScenario;
        problem.Extensions["errorCode"] = errorCode;

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}
