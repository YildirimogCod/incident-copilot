import { useCallback, useEffect, useState } from 'react';
import { checkHealth } from './api/chaosApi';
import { ChaosControlPanel } from './components/ChaosControlPanel';
import { HealthStatusBar } from './components/HealthStatusBar';
import { OrderTestRunner } from './components/OrderTestRunner';
import type { ServiceHealthStatus } from './types/chaos';
import './App.css';

export function App() {
  const [orderHealth, setOrderHealth] = useState<ServiceHealthStatus | null>(
    null
  );
  const [inventoryHealth, setInventoryHealth] =
    useState<ServiceHealthStatus | null>(null);
  const [healthLoading, setHealthLoading] = useState(false);

  const refreshHealth = useCallback(async () => {
    setHealthLoading(true);
    try {
      const [order, inventory] = await Promise.all([
        checkHealth('order'),
        checkHealth('inventory'),
      ]);
      setOrderHealth(order);
      setInventoryHealth(inventory);
    } finally {
      setHealthLoading(false);
    }
  }, []);

  useEffect(() => {
    void refreshHealth();
  }, [refreshHealth]);

  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <span className="app-eyebrow">Incident Copilot • Target Lab</span>
          <h1 className="app-title">Chaos Control &amp; Order Test Panel</h1>
        </div>
      </header>

      <main className="app-main">
        <HealthStatusBar
          orderHealth={orderHealth}
          inventoryHealth={inventoryHealth}
          loading={healthLoading}
          onRefresh={() => void refreshHealth()}
        />

        <div className="dashboard-grid">
          <ChaosControlPanel onChaosChanged={() => void refreshHealth()} />
          <OrderTestRunner />
        </div>
      </main>
    </div>
  );
}

export default App;
