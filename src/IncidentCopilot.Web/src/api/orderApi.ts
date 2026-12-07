import type {
  CreateOrderRequest,
  OrderResponse,
  OrderRunResult,
  ProblemDetails,
} from '../types/chaos';

export async function createOrder(
  productId: string,
  quantity: number
): Promise<OrderRunResult> {
  const payload: CreateOrderRequest = { productId, quantity };
  const startedAt = performance.now();
  const timestamp = new Date().toLocaleTimeString('tr-TR', {
    hour12: false,
  });

  try {
    const response = await fetch('/api/orders', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        Accept: 'application/json',
      },
      body: JSON.stringify(payload),
    });

    const rawText = await response.text().catch(() => '');
    const durationMs = Math.round(performance.now() - startedAt);

    let parsedBody: OrderResponse | ProblemDetails | string | null = null;
    if (rawText) {
      try {
        parsedBody = JSON.parse(rawText) as OrderResponse | ProblemDetails;
      } catch {
        parsedBody = rawText;
      }
    }

    return {
      status: response.status,
      ok: response.ok,
      durationMs,
      body: parsedBody,
      timestamp,
    };
  } catch (err) {
    const durationMs = Math.round(performance.now() - startedAt);
    return {
      status: null,
      ok: false,
      durationMs,
      body: {
        title: 'Ağ / Proxy Hatası',
        detail:
          err instanceof Error
            ? err.message
            : 'OrderApi isteği sırasında bağlantı hatası oluştu.',
      },
      timestamp,
    };
  }
}
