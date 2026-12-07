import type {
  ChaosSettings,
  ServiceHealthStatus,
  ServiceName,
} from '../types/chaos';

async function parseJsonOrThrow<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const text = await response.text().catch(() => '');
    throw new Error(
      `HTTP ${response.status}${text ? `: ${text}` : ''}`
    );
  }
  return (await response.json()) as T;
}

export async function getChaosState(): Promise<ChaosSettings> {
  const response = await fetch('/api/chaos', {
    method: 'GET',
    headers: { Accept: 'application/json' },
  });
  return parseJsonOrThrow<ChaosSettings>(response);
}

export async function updateChaosState(
  settings: ChaosSettings
): Promise<ChaosSettings> {
  const response = await fetch('/api/chaos', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      Accept: 'application/json',
    },
    body: JSON.stringify(settings),
  });
  return parseJsonOrThrow<ChaosSettings>(response);
}

export async function resetChaosState(): Promise<ChaosSettings> {
  const response = await fetch('/api/chaos', {
    method: 'DELETE',
    headers: { Accept: 'application/json' },
  });
  return parseJsonOrThrow<ChaosSettings>(response);
}

export async function checkHealth(
  service: ServiceName
): Promise<ServiceHealthStatus> {
  const url = service === 'order' ? '/health/order' : '/health/inventory';
  const checkedAt = new Date().toLocaleTimeString('tr-TR', {
    hour12: false,
  });

  try {
    const response = await fetch(url, {
      method: 'GET',
      cache: 'no-store',
    });
    const text = (await response.text().catch(() => '')).trim();
    const healthy = response.ok;

    return {
      service,
      healthy,
      statusCode: response.status,
      message: text || (healthy ? 'Healthy' : 'Unhealthy'),
      checkedAt,
    };
  } catch (err) {
    return {
      service,
      healthy: false,
      statusCode: null,
      message:
        err instanceof Error ? err.message : 'Servis erişilemiyor',
      checkedAt,
    };
  }
}
