import { useTranslation } from 'react-i18next';
import type { OverpaymentPeriodStats } from '../../../api/mortgage/models';
import { formatCurrency } from '../shared/helpers';
import { SUGGESTION_KEYS, type ProjectionStats, type SuggestionKey } from './types';

function StatCard({
  label,
  stats,
  onUseTotal,
}: {
  label: string;
  stats: OverpaymentPeriodStats;
  onUseTotal: () => void;
}) {
  const { t } = useTranslation();

  return (
    <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4 space-y-3">
      <p className="text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400">{label}</p>
      <div className="space-y-1">
        <div>
          <p className="text-xs text-dark-400 dark:text-gray-500">{t('mortgage.projection.avgOverpayment')}</p>
          <p className="text-base font-bold text-primary-700 dark:text-primary-400">{formatCurrency(stats.avgOverpayment)}</p>
        </div>
        <div className="flex items-end justify-between gap-2">
          <div>
            <p className="text-xs text-dark-400 dark:text-gray-500">{t('mortgage.projection.avgTotal')}</p>
            <p className="text-lg font-black text-dark-900 dark:text-gray-200">{formatCurrency(stats.avgTotal)}</p>
          </div>
          <button
            type="button"
            onClick={onUseTotal}
            className="shrink-0 px-2 py-1 text-xs font-bold rounded-lg bg-primary-600/10 dark:bg-primary-500/15 text-primary-700 dark:text-primary-400 hover:bg-primary-600/20 dark:hover:bg-primary-500/25 transition-colors border border-primary-600/20 dark:border-primary-500/20"
          >
            {t('mortgage.projection.useAsTarget')}
          </button>
        </div>
      </div>
    </div>
  );
}

export function ProjectionStatsSection({
  stats,
  onUseTotal,
}: {
  stats: ProjectionStats;
  onUseTotal: (value: number) => void;
}) {
  const { t } = useTranslation();

  const periodLabel = (key: SuggestionKey): string => {
    const map: Record<SuggestionKey, string> = {
      lastSixMonths: t('mortgage.projection.period.lastSixMonths'),
      lastYear: t('mortgage.projection.period.lastYear'),
      allTime: t('mortgage.projection.period.allTime'),
    };
    return map[key];
  };

  return (
    <div className="space-y-3">
      <p className="text-sm font-semibold text-dark-600 dark:text-gray-400">{t('mortgage.projection.statsHint')}</p>
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
        {SUGGESTION_KEYS.map((key) => (
          <StatCard
            key={key}
            label={periodLabel(key)}
            stats={stats[key]}
            onUseTotal={() => onUseTotal(stats[key].avgTotal)}
          />
        ))}
      </div>
    </div>
  );
}
