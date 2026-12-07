export interface ChaosSettings {
  latencyMs: number;
  forceError500: boolean;
  simulateDbLock: boolean;
}

export type ServiceName = 'order' | 'inventory';

export interface ServiceHealthStatus {
  service: ServiceName;
  healthy: boolean;
  statusCode: number | null;
  message: string;
  checkedAt: string;
}

export interface CreateOrderRequest {
  productId: string;
  quantity: number;
}

export interface OrderResponse {
  id: string;
  productId: string;
  quantity: number;
  status: string;
  createdAtUtc: string;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  chaosScenario?: string;
  errorCode?: string;
  errors?: Record<string, string[]>;
  [key: string]: unknown;
}

export interface OrderRunResult {
  status: number | null;
  ok: boolean;
  durationMs: number;
  body: OrderResponse | ProblemDetails | string | null;
  timestamp: string;
}
