import type { ServiceHealthStatus } from '../types/chaos';

interface HealthStatusBarProps {
  orderHealth: ServiceHealthStatus | null;
  inventoryHealth: ServiceHealthStatus | null;
  loading: boolean;
  onRefresh: () => void;
}

interface ServiceBadgeProps {
  label: string;
  port: string;
  status: ServiceHealthStatus | null;
}

function ServiceBadge({ label, port, status }: ServiceBadgeProps) {
  const isHealthy = status?.healthy ?? false;
  const badgeClass =
    status === null
      ? 'status-pill status-pill--pending'
      : isHealthy
        ? 'status-pill status-pill--healthy'
        : 'status-pill status-pill--unhealthy';

  const statusText =
    status === null
      ? 'Kontrol ediliyor...'
      : isHealthy
        ? `Healthy (${status.statusCode ?? 200})`
        : `Unhealthy (${status.statusCode ?? 'ERR'})`;

  return (
    <div className="health-item">
      <div className="health-item__meta">
        <span className="health-item__name">{label}</span>
        <span className="health-item__port">{port}</span>
      </div>
      <span className={badgeClass} title={status?.message ?? ''}>
        <span className="status-dot" />
        {statusText}
      </span>
    </div>
  );
}

export function HealthStatusBar({
  orderHealth,
  inventoryHealth,
  loading,
  onRefresh,
}: HealthStatusBarProps) {
  return (
    <section className="card health-bar" aria-label="Servis Sağlık Durumu">
      <div className="health-bar__services">
        <ServiceBadge label="OrderApi" port=":5101" status={orderHealth} />
        <ServiceBadge
          label="InventoryApi"
          port=":5102"
          status={inventoryHealth}
        />
      </div>
      <div className="health-bar__actions">
        {inventoryHealth?.checkedAt && (
          <span className="muted-text">
            Son kontrol: {inventoryHealth.checkedAt}
          </span>
        )}
        <button
          type="button"
          className="btn btn--secondary"
          onClick={onRefresh}
          disabled={loading}
        >
          {loading ? 'Yenileniyor...' : 'Yenile'}
        </button>
      </div>
    </section>
  );
}
