import { useTranslation } from 'react-i18next';
import type { ExternalFlowSummary } from '../../../../api/investments/models';
import { Panel } from '../../../../components/ui/Panel';
import { formatCurrency } from '../../shared/helpers';
import { StatCard } from '../../shared/StatCard';
import { YearlyFlowsChart } from './YearlyFlowsChart';

export function ExternalFlowsSummary({ summary }: { summary: ExternalFlowSummary }) {
  const { t } = useTranslation();
  const averageHint = t('investments.analysis.external.cards.avgYearsHint', { count: summary.yearsInAverage });

  return (
    <>
      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <StatCard
          title={t('investments.analysis.external.cards.totalDeposited')}
          value={formatCurrency(summary.totalDeposited)}
          hint={t('investments.analysis.external.cards.totalDepositedHint')}
        />
        <StatCard
          title={t('investments.analysis.external.cards.totalInLoans')}
          value={formatCurrency(summary.totalInLoans)}
          hint={t('investments.analysis.external.cards.totalInLoansHint')}
        />
        <StatCard
          title={t('investments.analysis.external.cards.avgYearlyDeposited')}
          value={formatCurrency(summary.averageYearlyDeposited)}
          hint={averageHint}
        />
        <StatCard
          title={t('investments.analysis.external.cards.avgYearlyNetFlow')}
          value={formatCurrency(summary.averageYearlyNetFlow)}
          hint={averageHint}
        />
      </div>

      <Panel title={t('investments.analysis.external.chart.title')}>
        <YearlyFlowsChart points={summary.yearlyPoints} />
      </Panel>
    </>
  );
}

export function ExternalFlowsSummarySkeleton() {
  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 animate-pulse">
      <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
      <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
      <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
      <div className="h-28 rounded-2xl bg-dark-100/70 dark:bg-dark-800/60" />
    </div>
  );
}
