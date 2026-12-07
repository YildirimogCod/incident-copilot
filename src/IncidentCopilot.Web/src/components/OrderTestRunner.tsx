import { useState } from 'react';
import { createOrder } from '../api/orderApi';
import type { OrderRunResult } from '../types/chaos';

function getStatusBadgeClass(result: OrderRunResult): string {
  if (result.status === null || result.status >= 500) {
    return 'status-pill status-pill--unhealthy';
  }
  if (result.status >= 400) {
    return 'status-pill status-pill--warn';
  }
  return 'status-pill status-pill--healthy';
}

export function OrderTestRunner() {
  const [productId, setProductId] = useState('PROD-001');
  const [quantity, setQuantity] = useState(1);
  const [running, setRunning] = useState(false);
  const [result, setResult] = useState<OrderRunResult | null>(null);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setRunning(true);
    try {
      const response = await createOrder(productId, quantity);
      setResult(response);
    } finally {
      setRunning(false);
    }
  }

  return (
    <section className="card panel">
      <div className="panel__header">
        <div>
          <h2 className="panel__title">Order Test Runner</h2>
          <p className="panel__subtitle">
            OrderApi (:5101) üzerinden uçtan uca sipariş akışını tetikle
          </p>
        </div>
        <span className="status-pill status-pill--neutral">POST /api/orders</span>
      </div>

      <form className="panel__body" onSubmit={handleSubmit}>
        <div className="form-grid">
          <div className="field">
            <label className="field__label" htmlFor="productIdInput">
              ProductId
            </label>
            <input
              id="productIdInput"
              type="text"
              className="input"
              value={productId}
              onChange={(e) => setProductId(e.target.value)}
              placeholder="PROD-001"
            />
          </div>

          <div className="field">
            <label className="field__label" htmlFor="quantityInput">
              Quantity
            </label>
            <input
              id="quantityInput"
              type="number"
              className="input"
              value={quantity}
              onChange={(e) => {
                const val = e.target.valueAsNumber;
                setQuantity(Number.isNaN(val) ? 0 : val);
              }}
            />
          </div>
        </div>

        <div className="panel__actions">
          <button
            type="submit"
            className="btn btn--primary"
            disabled={running}
          >
            {running ? 'İstek Gönderiliyor...' : 'Sipariş Oluştur (POST)'}
          </button>
        </div>

        {result && (
          <div className="result-box">
            <div className="result-box__meta">
              <span className={getStatusBadgeClass(result)}>
                HTTP {result.status ?? 'NETWORK ERR'}
              </span>
              <span className="metric-chip">{result.durationMs} ms</span>
              <span className="muted-text">{result.timestamp}</span>
            </div>
            <pre className="json-pre">
              {typeof result.body === 'string'
                ? result.body
                : JSON.stringify(result.body, null, 2)}
            </pre>
          </div>
        )}
      </form>
    </section>
  );
}
