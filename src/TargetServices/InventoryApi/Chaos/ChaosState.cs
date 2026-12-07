namespace InventoryApi.Chaos;

// BEST PRACTICE (Immutable Snapshot Record):
// Kaos ayarlarını değişmez (immutable) bir `sealed record` olarak tanımlamak,
// `GetSnapshot()` ile dışarıya alınan bir ayarın middleware yürütmesi sırasında
// başka bir istek tarafından yarıda değiştirilmesini (torn read) engeller.
public sealed record ChaosSettings(
    int LatencyMs = 0,
    bool ForceError500 = false,
    bool SimulateDbLock = false);

// BEST PRACTICE (Singleton Thread-Safety & Atomik Snapshot):
// `ChaosState`, uygulama genelinde tekil (Singleton) olarak paylaşılacağı ve aynı anda
// hem gelen istekler (`ChaosMiddleware`, `ChaosHealthCheck`) tarafından okunup hem de
// kontrol endpoint'leri (`ChaosController`) tarafından güncelleneceği için `Lock` ile korunur.
public sealed class ChaosState
{
    private readonly Lock _syncRoot = new();
    private ChaosSettings _current = new();

    // BEST PRACTICE (Tutarlı Anlık Görüntü / Snapshot Read):
    // Üç alan birden tek bir immutable `ChaosSettings` referansında tutulduğu ve kilit altında
    // okunduğu için çağıran taraf her zaman tutarlı bir ayar seti alır.
    public ChaosSettings GetSnapshot()
    {
        lock (_syncRoot)
        {
            return _current;
        }
    }

    // BEST PRACTICE (Savunmacı Doğrulama & Atomik Güncelleme):
    // Negatif gecikme değeri `ArgumentOutOfRangeException.ThrowIfNegative` ile sınırda reddedilir;
    // tüm alanlar tek bir kilit bloğu içinde atomik olarak güncellenir.
    public ChaosSettings Update(int latencyMs, bool forceError500, bool simulateDbLock)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(latencyMs);

        lock (_syncRoot)
        {
            _current = new ChaosSettings(latencyMs, forceError500, simulateDbLock);
            return _current;
        }
    }

    // Tüm kaos ayarlarını varsayılan değerlere (`LatencyMs = 0`, `ForceError500 = false`, `SimulateDbLock = false`) döndürür.
    public ChaosSettings Reset()
    {
        lock (_syncRoot)
        {
            _current = new ChaosSettings();
            return _current;
        }
    }
}
