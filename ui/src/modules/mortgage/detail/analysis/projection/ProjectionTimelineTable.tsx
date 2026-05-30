import { useTranslation } from 'react-i18next';
import { formatCurrency, formatDate } from '../../../shared/helpers';
import type { TimelineItem } from './types';

export function ProjectionTimelineTable({
  timeline,
  showAll,
  onToggleShowAll,
  visibleRows,
}: {
  timeline: TimelineItem[];
  showAll: boolean;
  onToggleShowAll: () => void;
  visibleRows: number;
}) {
  const { t } = useTranslation();
  const rows = showAll ? timeline : timeline.slice(0, visibleRows);

  return (
    <>
      <div className="overflow-x-auto rounded-2xl border border-primary-600/15 dark:border-primary-500/10">
        <table className="w-full text-sm">
          <thead>
            <tr className="bg-white/40 dark:bg-dark-800/60 text-xs font-bold uppercase tracking-wider text-dark-500 dark:text-gray-400">
              <th className="px-4 py-3 text-left">{t('mortgage.projection.table.date')}</th>
              <th className="px-4 py-3 text-left">{t('mortgage.projection.table.type')}</th>
              <th className="px-4 py-3 text-right">{t('mortgage.projection.table.balance')}</th>
              <th className="px-4 py-3 text-right">{t('mortgage.projection.table.principal')}</th>
              <th className="px-4 py-3 text-right">{t('mortgage.projection.table.interest')}</th>
              <th className="px-4 py-3 text-right">{t('mortgage.projection.table.total')}</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-primary-600/8 dark:divide-primary-500/8">
            {rows.map((item, idx) =>
              item.kind === 'installment' ? (
                <tr key={`inst-${item.number}`} className={idx % 2 === 0 ? 'bg-white/20 dark:bg-dark-900/20' : ''}>
                  <td className="px-4 py-2 font-mono text-dark-700 dark:text-gray-300 whitespace-nowrap">{formatDate(item.date)}</td>
                  <td className="px-4 py-2">
                    <span className="inline-flex items-center gap-1">
                      <span className="w-2 h-2 rounded-full bg-primary-500/60 shrink-0" />
                      <span className="text-dark-600 dark:text-gray-400">{t('mortgage.timeline.installment')} #{item.number}</span>
                    </span>
                  </td>
                  <td className="px-4 py-2 text-right font-mono text-dark-600 dark:text-gray-400">{formatCurrency(item.balance)}</td>
                  <td className="px-4 py-2 text-right font-mono text-dark-700 dark:text-gray-300">{formatCurrency(item.principalAmount)}</td>
                  <td className="px-4 py-2 text-right font-mono text-dark-500 dark:text-gray-500">{formatCurrency(item.interestAmount)}</td>
                  <td className="px-4 py-2 text-right font-bold font-mono text-dark-900 dark:text-gray-200">{formatCurrency(item.installmentAmount)}</td>
                </tr>
              ) : (
                <tr key={`ovp-${item.date}-${idx}`} className={idx % 2 === 0 ? 'bg-white/20 dark:bg-dark-900/20' : ''}>
                  <td className="px-4 py-2 font-mono text-dark-700 dark:text-gray-300 whitespace-nowrap">{formatDate(item.date)}</td>
                  <td className="px-4 py-2">
                    <span className="inline-flex items-center gap-1">
                      <span className="w-2 h-2 rounded-full bg-emerald-500/60 shrink-0" />
                      <span className="text-emerald-700 dark:text-emerald-400">{t('mortgage.timeline.overpayment')}</span>
                    </span>
                  </td>
                  <td className="px-4 py-2 text-right font-mono text-dark-600 dark:text-gray-400">—</td>
                  <td className="px-4 py-2 text-right font-mono text-emerald-700 dark:text-emerald-400">{formatCurrency(item.principalReduction)}</td>
                  <td className="px-4 py-2 text-right font-mono text-dark-500 dark:text-gray-500">—</td>
                  <td className="px-4 py-2 text-right font-bold font-mono text-emerald-700 dark:text-emerald-400">{formatCurrency(item.amount)}</td>
                </tr>
              )
            )}
          </tbody>
        </table>
      </div>

      {timeline.length > visibleRows && (
        <div className="flex justify-center">
          <button
            type="button"
            onClick={onToggleShowAll}
            className="px-4 py-2 text-sm font-bold rounded-xl border border-primary-600/30 dark:border-primary-500/20 bg-white/30 dark:bg-dark-800/40 text-dark-700 dark:text-gray-300 hover:border-primary-600/50 dark:hover:border-primary-500/35 transition-colors"
          >
            {showAll
              ? t('mortgage.timeline.showLess')
              : t('mortgage.timeline.showMoreFutureEvents', { count: timeline.length - visibleRows })}
          </button>
        </div>
      )}
    </>
  );
}
