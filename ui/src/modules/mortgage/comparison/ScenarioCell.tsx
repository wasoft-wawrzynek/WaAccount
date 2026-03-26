import { useTranslation } from 'react-i18next';
import { formatCurrency } from '../shared/helpers';

interface Props {
  totalPaid: number;
  remainingPrincipal: number;
  totalCost: number;
  ended: boolean;
}

export function ScenarioCell({ totalPaid, remainingPrincipal, totalCost, ended }: Props) {
  const { t } = useTranslation();

  return (
    <div className={`flex items-center gap-2 md:gap-3 ${ended ? 'opacity-40' : ''}`}>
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
  );
}
