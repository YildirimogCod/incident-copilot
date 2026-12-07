using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace InventoryApi.Chaos;

// BEST PRACTICE (Gerçekçi Sağlık Sinyali / Health Check Entegrasyonu):
// Kaos aktifken iş endpoint'leri hata dönerken `/health` hâlâ "Healthy" dönseydi, izleme sistemleri
// (Kubernetes probları, load balancer, Incident Copilot) servisin sağlıklı olduğunu sanıp yanlış karar verirdi.
// `IHealthCheck` ile kaos durumu sağlık sinyaline yansıtılır; Unhealthy durumda `/health` otomatik olarak `503` döner.
//
// Not: Yalnızca gecikme (`LatencyMs`) aktifken servis yavaş ama çalışır durumda olduğu için Healthy kabul edilir.
public sealed class ChaosHealthCheck(ChaosState chaosState) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var snapshot = chaosState.GetSnapshot();

        // BEST PRACTICE (Teşhis Verisi / Diagnostic Data):
        // `data` sözlüğü, detaylı health check yanıt yazıcıları (ör. JSON response writer) kullanıldığında
        // hangi kaos ayarının aktif olduğunu görünür kılar.
        var data = new Dictionary<string, object>
        {
            ["latencyMs"] = snapshot.LatencyMs,
            ["forceError500"] = snapshot.ForceError500,
            ["simulateDbLock"] = snapshot.SimulateDbLock
        };

        if (snapshot.SimulateDbLock || snapshot.ForceError500)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                description: "Chaos senaryosu aktif: servis hata üretiyor.",
                data: data));
        }

        return Task.FromResult(HealthCheckResult.Healthy(
            description: "Aktif bir hata üreten chaos senaryosu yok.",
            data: data));
    }
}
