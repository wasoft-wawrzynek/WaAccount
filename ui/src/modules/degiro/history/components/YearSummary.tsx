import { useTranslation } from 'react-i18next';
import { formatCurrency } from '../../shared/helpers';

interface YearSummaryProps {
  itemsCount: number;
  totalPln: number;
  totalLabel: string;
}

export function YearSummary({ itemsCount, totalPln, totalLabel }: YearSummaryProps) {
  const { t } = useTranslation();

  return (
    <div className="flex gap-3">
      <div className="flex-none w-1/4 sm:flex-1 rounded-xl border border-primary-600/20 dark:border-primary-500/20 bg-white/30 dark:bg-dark-900/40 px-4 py-3">
        <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">
          {t('degiro.summary.count')}
        </p>
        <p className="text-sm font-bold text-dark-900 dark:text-white">{itemsCount}</p>
      </div>
      <div className="flex-1 rounded-xl border border-primary-600/20 dark:border-primary-500/20 bg-white/30 dark:bg-dark-900/40 px-4 py-3">
        <p className="text-xs uppercase tracking-wide font-bold text-light-700 dark:text-gray-400">
          {totalLabel}
        </p>
        <p className="text-sm font-bold text-dark-900 dark:text-white">{formatCurrency(totalPln, 'PLN')}</p>
      </div>
    </div>
  );
}
