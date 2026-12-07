import { useEffect, useState } from 'react';
import {
  getChaosState,
  resetChaosState,
  updateChaosState,
} from '../api/chaosApi';
import type { ChaosSettings } from '../types/chaos';

interface ChaosControlPanelProps {
  onChaosChanged?: () => void;
}

const DEFAULT_SETTINGS: ChaosSettings = {
  latencyMs: 0,
  forceError500: false,
  simulateDbLock: false,
};

const QUICK_LATENCIES = [0, 3000, 7000];

export function ChaosControlPanel({ onChaosChanged }: ChaosControlPanelProps) {
  const [settings, setSettings] = useState<ChaosSettings>(DEFAULT_SETTINGS);
  const [activeSettings, setActiveSettings] =
    useState<ChaosSettings>(DEFAULT_SETTINGS);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [feedback, setFeedback] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    async function loadInitial() {
      setLoading(true);
      setError(null);
      try {
        const current = await getChaosState();
        if (!cancelled) {
          setSettings(current);
          setActiveSettings(current);
        }
      } catch (err) {
        if (!cancelled) {
          setError(
            err instanceof Error
              ? `Mevcut kaos durumu alınamadı: ${err.message}`
              : 'Mevcut kaos durumu alınamadı.'
          );
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    }

    void loadInitial();
    return () => {
      cancelled = true;
    };
  }, []);

  async function handleApply(e: React.FormEvent) {
    e.preventDefault();
    setSaving(true);
    setError(null);
    setFeedback(null);

    const sanitizedLatency = Number.isFinite(settings.latencyMs)
      ? Math.max(0, Math.trunc(settings.latencyMs))
      : 0;

    try {
      const updated = await updateChaosState({
        ...settings,
        latencyMs: sanitizedLatency,
      });
      setSettings(updated);
      setActiveSettings(updated);
      setFeedback('Kaos ayarları güncellendi.');
      onChaosChanged?.();
    } catch (err) {
      setError(
        err instanceof Error
          ? `Ayarlar uygulanamadı: ${err.message}`
          : 'Ayarlar uygulanamadı.'
      );
    } finally {
      setSaving(false);
    }
  }

  async function handleReset() {
    setSaving(true);
    setError(null);
    setFeedback(null);

    try {
      const reset = await resetChaosState();
      setSettings(reset);
      setActiveSettings(reset);
      setFeedback('Tüm kaos ayarları sıfırlandı.');
      onChaosChanged?.();
    } catch (err) {
      setError(
        err instanceof Error
          ? `Sıfırlama başarısız: ${err.message}`
          : 'Sıfırlama başarısız.'
      );
    } finally {
      setSaving(false);
    }
  }

  const hasActiveChaos =
    activeSettings.latencyMs > 0 ||
    activeSettings.forceError500 ||
    activeSettings.simulateDbLock;

  return (
    <section className="card panel">
      <div className="panel__header">
        <div>
          <h2 className="panel__title">Chaos Control Panel</h2>
          <p className="panel__subtitle">
            InventoryApi (:5102) arıza ve gecikme enjeksiyonu
          </p>
        </div>
        <span
          className={
            hasActiveChaos
              ? 'status-pill status-pill--warn'
              : 'status-pill status-pill--neutral'
          }
        >
          {hasActiveChaos ? 'Chaos Aktif' : 'Normal Mod'}
        </span>
      </div>

      {loading ? (
        <p className="muted-text">Kaos durumu yükleniyor...</p>
      ) : (
        <form className="panel__body" onSubmit={handleApply}>
          <div className="field">
            <label className="field__label" htmlFor="latencyMsInput">
              Gecikme (LatencyMs)
            </label>
            <div className="latency-row">
              <input
                id="latencyMsInput"
                type="number"
                min={0}
                step={100}
                className="input"
                value={settings.latencyMs}
                onChange={(e) => {
                  const val = e.target.valueAsNumber;
                  setSettings((prev) => ({
                    ...prev,
                    latencyMs: Number.isNaN(val) ? 0 : Math.max(0, val),
                  }));
                }}
              />
              <div className="quick-buttons">
                {QUICK_LATENCIES.map((ms) => (
                  <button
                    key={ms}
                    type="button"
                    className={`btn btn--chip ${
                      settings.latencyMs === ms ? 'btn--chip-active' : ''
                    }`}
                    onClick={() =>
                      setSettings((prev) => ({ ...prev, latencyMs: ms }))
                    }
                  >
                    {ms} ms
                  </button>
                ))}
              </div>
            </div>
            <span className="field__hint">
              OrderApi HTTP timeout süresi 5000 ms&apos;dir (7000 ms seçilirse 503
              timeout tetiklenir).
            </span>
          </div>

          <div className="toggle-list">
            <label className="toggle-item">
              <input
                type="checkbox"
                checked={settings.forceError500}
                onChange={(e) =>
                  setSettings((prev) => ({
                    ...prev,
                    forceError500: e.target.checked,
                  }))
                }
              />
              <div className="toggle-item__text">
                <span className="toggle-item__title">ForceError500</span>
                <span className="toggle-item__desc">
                  InventoryApi uçlarında HTTP 500 (ERR-INV-500) döndürür
                </span>
              </div>
            </label>

            <label className="toggle-item">
              <input
                type="checkbox"
                checked={settings.simulateDbLock}
                onChange={(e) =>
                  setSettings((prev) => ({
                    ...prev,
                    simulateDbLock: e.target.checked,
                  }))
                }
              />
              <div className="toggle-item__text">
                <span className="toggle-item__title">SimulateDbLock</span>
                <span className="toggle-item__desc">
                  DB Deadlock simülasyonu ile HTTP 503 (ERR-DB-DEADLOCK)
                  döndürür
                </span>
              </div>
            </label>
          </div>

          {error && <div className="alert alert--error">{error}</div>}
          {feedback && <div className="alert alert--success">{feedback}</div>}

          <div className="panel__actions">
            <button
              type="submit"
              className="btn btn--primary"
              disabled={saving}
            >
              {saving ? 'Uygulanıyor...' : 'Ayarları Uygula'}
            </button>
            <button
              type="button"
              className="btn btn--danger"
              onClick={handleReset}
              disabled={saving}
            >
              Sıfırla (Reset)
            </button>
          </div>
        </form>
      )}
    </section>
  );
}
