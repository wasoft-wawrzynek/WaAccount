import { useTranslation } from 'react-i18next';
import { formatCurrency } from '../shared/helpers';

interface Props {
  installmentAmount: number | null;
  totalPaid: number;
  remainingPrincipal: number;
  totalCost: number;
  ended: boolean;
}

export function ScenarioCell({ installmentAmount, totalPaid, remainingPrincipal, totalCost, ended }: Props) {
  const { t } = useTranslation();

  return (
    <div className={`space-y-1 ${ended ? 'opacity-40' : ''}`}>
      <div className="flex items-baseline gap-1.5">
        <span className="text-sm md:text-base font-semibold text-dark-800 dark:text-gray-100 tabular-nums">
          {installmentAmount !== null ? formatCurrency(installmentAmount) : '—'}
        </span>
        <span className="text-[10px] text-dark-400 dark:text-gray-500">{t('mortgage.comparison.installmentLabel')}</span>
      </div>
      <div className="flex items-center gap-2 md:gap-3">
        <div className="text-base md:text-lg font-medium text-dark-800 dark:text-gray-100 tabular-nums">
          {formatCurrency(totalCost)}
        </div>
        <div className="grid grid-cols-[auto_1fr] gap-x-1.5 text-[10px] md:text-xs leading-tight">
          <div className="text-dark-500 dark:text-gray-400 tabular-nums text-right">{formatCurrency(totalPaid)}</div>
          <div className="text-dark-400 dark:text-gray-500">{t('mortgage.comparison.totalPaid')}</div>
          <div className="text-dark-500 dark:text-gray-400 tabular-nums text-right">{formatCurrency(remainingPrincipal)}</div>
          <div className="text-dark-400 dark:text-gray-500">{t('mortgage.comparison.remainingLabel')}</div>
        </div>
      </div>
    </div>
  );
}
