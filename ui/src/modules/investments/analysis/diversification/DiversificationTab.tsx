import { useTranslation } from 'react-i18next';
import { getInvestmentsDiversification } from '../../../../api/investments/endpoints';
import { ErrorBanner } from '../../../../components/ui/ErrorBanner';
import { Panel } from '../../../../components/ui/Panel';
import { useAsyncData } from '../../../../hooks/useAsyncData';
import { DimensionCard } from './DimensionCard';
import { buildDimensions } from './dimensions';
import { UnvaluedAccountsNotice } from './UnvaluedAccountsNotice';

/** How the portfolio splits by liquidity, currency and market impact. */
export function DiversificationTab() {
  const { t } = useTranslation();
  const { data: summary, error, reload } = useAsyncData(getInvestmentsDiversification, []);

  if (error) {
    return <ErrorBanner message={error.message} onRetry={reload} />;
  }

  if (!summary) {
    return <DiversificationSkeleton />;
  }

  if (summary.accountCount === 0) {
    return (
      <Panel>
        <p className="text-sm text-dark-600 dark:text-dark-300">{t('investments.analysis.diversification.noAccounts')}</p>
      </Panel>
    );
  }

  return (
    <section className="space-y-6">
      {summary.valuedAccountCount === 0 ? (
        <section className="rounded-2xl border border-amber-400/40 dark:border-amber-500/40 bg-amber-50/60 dark:bg-amber-950/20 p-4 sm:p-5">
          <p className="text-sm font-semibold text-amber-700 dark:text-amber-300">
            {t('investments.analysis.diversification.noValuedAccounts')}
          </p>
        </section>
      ) : null}

      {summary.unvaluedAccounts.length > 0 ? <UnvaluedAccountsNotice accounts={summary.unvaluedAccounts} /> : null}

      <div className="grid grid-cols-1 xl:grid-cols-2 gap-5">
        {buildDimensions(summary, t).map((dimension) => (
          <DimensionCard key={dimension.id} dimension={dimension} />
        ))}
      </div>
    </section>
  );
}

function DiversificationSkeleton() {
  return (
    <section className="space-y-4">
      <div className="rounded-2xl border border-dark-200/70 dark:border-dark-700/80 bg-white/50 dark:bg-dark-900/35 p-4 sm:p-5 animate-pulse">
        <div className="h-5 w-56 rounded bg-dark-200/70 dark:bg-dark-700/70" />
        <div className="mt-3 h-4 w-11/12 rounded bg-dark-200/60 dark:bg-dark-700/60" />
        <div className="mt-4 flex gap-2">
          <div className="h-7 w-48 rounded-full bg-dark-200/70 dark:bg-dark-700/70" />
          <div className="h-7 w-44 rounded-full bg-dark-200/70 dark:bg-dark-700/70" />
        </div>
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-2 gap-4 animate-pulse">
        <div className="h-72 rounded-2xl bg-dark-100/80 dark:bg-dark-800/60" />
        <div className="h-72 rounded-2xl bg-dark-100/80 dark:bg-dark-800/60" />
        <div className="h-72 rounded-2xl bg-dark-100/80 dark:bg-dark-800/60" />
      </div>
    </section>
  );
}
