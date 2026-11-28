import { useMemo } from 'react';
import { getExternalFlowSummary } from '../../../../api/investments/endpoints';
import { ErrorBanner } from '../../../../components/ui/ErrorBanner';
import { useAsyncData } from '../../../../hooks/useAsyncData';
import { ExternalFlowsOperations } from './ExternalFlowsOperations';
import { ExternalFlowsSummary, ExternalFlowsSummarySkeleton } from './ExternalFlowsSummary';

/** Money entering and leaving the investments: totals, yearly chart and the operations behind them. */
export function ExternalFlowsTab() {
  const { data: summary, error, reload } = useAsyncData(getExternalFlowSummary, []);
  const availableYears = useMemo(
    () => (summary?.yearlyPoints ?? []).map((point) => point.year).sort((a, b) => b - a),
    [summary]
  );

  return (
    <section className="space-y-6">
      {error ? (
        <ErrorBanner message={error.message} onRetry={reload} />
      ) : summary ? (
        <ExternalFlowsSummary summary={summary} />
      ) : (
        <ExternalFlowsSummarySkeleton />
      )}

      <ExternalFlowsOperations availableYears={availableYears} />
    </section>
  );
}
