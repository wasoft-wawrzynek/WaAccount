import { useTranslation } from 'react-i18next';
import type { MortgageStats } from '../../../api/mortgage/models';

const formatCurrency = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' }).format(value);

const formatPercent = (value: number): string => `${value.toFixed(2)}%`;

interface Props {
  stats: MortgageStats;
}

export function MortgageStatsPanel({ stats }: Props) {
  const { t } = useTranslation();

  const principalProgress = Math.min(100, Math.max(0, stats.progress.principalPaidPercentage));
  const installmentProgress = Math.min(100, Math.max(0, stats.progress.installmentsPaidPercentage));

  return (
    <div className="space-y-3 rounded-2xl border border-primary-500/20 bg-white/35 px-4 py-4 dark:bg-dark-900/20">
      <div className="flex items-center justify-between gap-3">
        <h3 className="text-sm font-black uppercase tracking-[0.14em] text-dark-700 dark:text-gray-300">
          {t('mortgage.timeline.stats.title')}
        </h3>
        <span className="text-xs font-semibold text-dark-500 dark:text-gray-500">
          {t('mortgage.timeline.stats.asOfToday')}
        </span>
      </div>

      <div className="grid grid-cols-1 gap-2 sm:grid-cols-2 xl:grid-cols-3">
        <StatCard
          label={t('mortgage.timeline.stats.totalCostSoFar')}
          value={formatCurrency(stats.asOfToday.totalCost)}
          tone="neutral"
        />
        <StatCard
          label={t('mortgage.timeline.stats.currentBalance')}
          value={formatCurrency(stats.asOfToday.currentBalance)}
          tone="warning"
        />
        <StatCard
          label={t('mortgage.timeline.stats.totalInterestPaidSoFar')}
          value={formatCurrency(stats.asOfToday.totalInterestPaid)}
          tone="danger"
        />
      </div>

      <div className="grid grid-cols-1 gap-2 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard
          label={t('mortgage.timeline.stats.predictedTotalCost')}
          value={formatCurrency(stats.forecast.totalPredictedCost)}
          tone="neutral"
        />
        <StatCard
          label={t('mortgage.timeline.stats.predictedInstallmentsCost')}
          value={formatCurrency(stats.forecast.totalInstallmentsCost)}
          tone="neutral"
        />
        <StatCard
          label={t('mortgage.timeline.stats.predictedOverpaymentsCost')}
          value={formatCurrency(stats.forecast.totalOverpaymentsCost)}
          tone="success"
        />
        <StatCard
          label={t('mortgage.timeline.stats.totalInterestOverall')}
          value={formatCurrency(stats.forecast.totalInterest)}
          tone="danger"
        />
      </div>

      <div className="grid grid-cols-1 gap-2 sm:grid-cols-3">
        <StatCard
          label={t('mortgage.timeline.stats.overpaymentsTotalSoFar')}
          value={formatCurrency(stats.overpayments.totalAmount)}
          tone="success"
        />
        <StatCard
          label={t('mortgage.timeline.stats.overpaymentsPrincipalSoFar')}
          value={formatCurrency(stats.overpayments.principalPart)}
          tone="success"
        />
        <StatCard
          label={t('mortgage.timeline.stats.overpaymentsInterestSoFar')}
          value={formatCurrency(stats.overpayments.interestPart)}
          tone="danger"
        />
      </div>

      <div className="grid grid-cols-1 gap-3 lg:grid-cols-2">
        <ProgressCard
          label={t('mortgage.timeline.stats.principalPaidProgress')}
          value={`${formatCurrency(stats.progress.principalPaid)} / ${formatCurrency(stats.progress.totalPlannedPrincipal)}`}
          percentage={principalProgress}
          percentageText={formatPercent(stats.progress.principalPaidPercentage)}
          barClass="bg-emerald-500"
        />
        <ProgressCard
          label={t('mortgage.timeline.stats.installmentsPaidProgress')}
          value={`${stats.progress.installmentsPaidCount} / ${stats.progress.installmentsTotalCount}`}
          percentage={installmentProgress}
          percentageText={formatPercent(stats.progress.installmentsPaidPercentage)}
          barClass="bg-sky-500"
        />
      </div>
    </div>
  );
}

function StatCard({
  label,
  value,
  tone,
}: {
  label: string;
  value: string;
  tone: 'neutral' | 'success' | 'danger' | 'warning';
}) {
  const toneClass = {
    neutral: 'bg-slate-100/50 dark:bg-slate-800/30 text-dark-900 dark:text-slate-100',
    success: 'bg-emerald-100/55 dark:bg-emerald-900/20 text-emerald-900 dark:text-emerald-200',
    danger: 'bg-red-100/55 dark:bg-red-900/20 text-red-900 dark:text-red-200',
    warning: 'bg-amber-100/60 dark:bg-amber-900/20 text-amber-900 dark:text-amber-200',
  }[tone];

  return (
    <div className={`rounded-xl px-3 py-3 ${toneClass}`}>
      <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-current/75">{label}</div>
      <div className="mt-1 text-base font-black md:text-lg">{value}</div>
    </div>
  );
}

function ProgressCard({
  label,
  value,
  percentage,
  percentageText,
  barClass,
}: {
  label: string;
  value: string;
  percentage: number;
  percentageText: string;
  barClass: string;
}) {
  return (
    <div className="rounded-xl border border-slate-300/50 bg-slate-50/45 p-3 dark:border-slate-700/60 dark:bg-slate-900/35">
      <div className="flex items-center justify-between gap-2">
        <div className="text-[11px] font-semibold uppercase tracking-[0.14em] text-slate-500 dark:text-slate-400">{label}</div>
        <div className="text-sm font-black text-slate-700 dark:text-slate-200">{percentageText}</div>
      </div>
      <div className="mt-1 text-sm font-semibold text-slate-700 dark:text-slate-300">{value}</div>
      <div className="mt-2 h-2 rounded-full bg-slate-200 dark:bg-slate-700">
        <div className={`h-full rounded-full ${barClass}`} style={{ width: `${percentage}%` }} />
      </div>
    </div>
  );
}
