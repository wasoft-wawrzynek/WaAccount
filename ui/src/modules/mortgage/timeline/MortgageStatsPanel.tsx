import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageStats } from '../../../api/mortgage/endpoints';
import type { MortgageStats } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { formatCurrency } from '../shared/helpers';
import { MortgageStatsHeadlineMetric } from './MortgageStatsHeadlineMetric';
import { MortgageStatsPaymentCard } from './MortgageStatsPaymentCard';

interface Props {
  mortgageId: number;
}

const formatPercentValue = (value: number): string => `${value.toFixed(2)}%`;

export function MortgageStatsPanel({ mortgageId }: Props) {
  const { t } = useTranslation();
  const tRef = useRef(t);
  tRef.current = t;
  const [stats, setStats] = useState<MortgageStats | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadStats = useCallback(async () => {
    try {
      setLoading(true);
      setError('');
      const data = await getMortgageStats(mortgageId);
      setStats(data);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    loadStats();
  }, [loadStats]);

  if (loading) {
    return (
      <section className="rounded-2xl border border-dark-200/70 dark:border-slate-700/80 bg-gradient-to-br from-white/60 to-white/35 dark:from-slate-900/40 dark:to-slate-900/20 p-4 md:p-5 animate-pulse">
        <div className="h-4 w-48 rounded bg-dark-200/60 dark:bg-slate-700/70" />
        <div className="mt-4 grid grid-cols-1 md:grid-cols-3 gap-3">
          <div className="h-20 rounded-xl bg-dark-100/80 dark:bg-slate-800/60" />
          <div className="h-20 rounded-xl bg-dark-100/80 dark:bg-slate-800/60" />
          <div className="h-20 rounded-xl bg-dark-100/80 dark:bg-slate-800/60" />
        </div>
      </section>
    );
  }

  if (error || !stats) {
    return (
      <section className="rounded-2xl border border-red-300/70 dark:border-red-500/30 bg-red-50/60 dark:bg-red-950/20 px-4 py-3 flex items-center gap-3">
        <p className="text-sm text-red-700 dark:text-red-300">{error || t('common.error')}</p>
        <button
          type="button"
          onClick={loadStats}
          className="ml-auto text-sm font-semibold text-red-700 dark:text-red-300 underline underline-offset-2 hover:text-red-800 dark:hover:text-red-200"
        >
          {t('common.retry')}
        </button>
      </section>
    );
  }

  return (
    <section className="rounded-2xl border border-dark-200/70 dark:border-slate-700/80 bg-gradient-to-br from-white/75 via-white/55 to-slate-100/40 dark:from-slate-900/55 dark:via-slate-900/35 dark:to-slate-950/25 px-4 py-4 md:px-5 md:py-5">
      <header>
        <h3 className="text-base md:text-lg font-black text-dark-900 dark:text-slate-100">
          {t('mortgage.timeline.stats.title')}
        </h3>
      </header>

      <div className="mt-4 grid grid-cols-1 md:grid-cols-3 gap-x-6 gap-y-4 md:gap-y-3 md:divide-x md:divide-dark-200/60 dark:md:divide-slate-700/70">
        <MortgageStatsHeadlineMetric
          label={t('mortgage.timeline.stats.currentBalance')}
          value={formatCurrency(stats.costs.currentBalance)}
        />
        <div className="md:pl-6">
          <MortgageStatsHeadlineMetric
            label={t('mortgage.timeline.stats.installmentsProgress')}
            value={formatPercentValue(stats.progress.installmentsProgress)}
            detail={t('mortgage.timeline.stats.installmentsPaidOfTotal', {
              paid: stats.progress.installmentsPaid,
              total: stats.progress.installmentsTotal,
            })}
            progress={stats.progress.installmentsProgress}
          />
        </div>
        <div className="md:pl-6">
          <MortgageStatsHeadlineMetric
            label={t('mortgage.timeline.stats.principalProgress')}
            value={formatPercentValue(stats.progress.principalProgress)}
            detail={t('mortgage.timeline.stats.principalPaidOfTotal', {
              paid: formatCurrency(stats.progress.principalPaid),
              total: formatCurrency(stats.progress.principalTotal),
            })}
            progress={stats.progress.principalProgress}
          />
        </div>
      </div>

      <div className="mt-4 md:mt-5 grid grid-cols-1 xl:grid-cols-2 gap-3 md:gap-4">
        <div className="space-y-3">
          <p className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-400 dark:text-slate-500">
            {t('mortgage.timeline.stats.currentTopic')}
          </p>
          <MortgageStatsPaymentCard
            title={t('mortgage.timeline.stats.currentInstallments')}
            stats={stats.costs.currentInstallments}
            accentClass="text-sky-700 dark:text-sky-300"
          />
          <MortgageStatsPaymentCard
            title={t('mortgage.timeline.stats.currentOverpayments')}
            stats={stats.costs.currentOverpayments}
            accentClass="text-emerald-700 dark:text-emerald-300"
          />
        </div>

        <div className="space-y-3">
          <p className="text-[11px] font-black uppercase tracking-[0.2em] text-dark-400 dark:text-slate-500">
            {t('mortgage.timeline.stats.forecastTopic')}
          </p>
          <MortgageStatsPaymentCard
            title={t('mortgage.timeline.stats.predictedInstallments')}
            stats={stats.costs.predictedInstallments}
            accentClass="text-indigo-700 dark:text-indigo-300"
          />
          <MortgageStatsPaymentCard
            title={t('mortgage.timeline.stats.predictedTotal')}
            stats={stats.costs.predictedTotal}
            accentClass="text-fuchsia-700 dark:text-fuchsia-300"
          />
        </div>
      </div>
    </section>
  );
}
