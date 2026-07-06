import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../../../components/ui/AppButton';
import { formatCurrency } from '../../../shared/helpers';
import { ErrorAlert } from '../../../shared/components/EditorCommon';
import { SUGGESTION_KEYS, type ProjectionStats, type SuggestionKey } from './types';

type TabKey = SuggestionKey | 'custom';
const ALL_TABS: TabKey[] = [...SUGGESTION_KEYS, 'custom'];

export function ProjectionStatsSection({
  stats,
  monthlyPayment,
  onChangePayment,
  onGenerate,
  generating,
  generateError,
}: {
  stats: ProjectionStats;
  monthlyPayment: string;
  onChangePayment: (value: string) => void;
  onGenerate: () => void;
  generating: boolean;
  generateError: string;
}) {
  const { t } = useTranslation();
  const [activeKey, setActiveKey] = useState<TabKey>('lastSixMonths');

  const periodLabel = (key: TabKey): string => {
    const map: Record<TabKey, string> = {
      lastSixMonths: t('mortgage.projection.period.lastSixMonths'),
      lastYear: t('mortgage.projection.period.lastYear'),
      allTime: t('mortgage.projection.period.allTime'),
      custom: t('mortgage.projection.period.custom'),
    };
    return map[key];
  };

  const handleTabClick = (key: TabKey) => {
    setActiveKey(key);
    if (key !== 'custom') {
      onChangePayment(Math.round(stats[key].avgTotal).toString());
    }
  };

  const handleGenerateClick = () => {
    if (activeKey !== 'custom') {
      onChangePayment(Math.round(stats[activeKey as SuggestionKey].avgTotal).toString());
    }
    // we need to set a small timeout if state relies on onChangePayment and then onGenerate directly
    // but the best way is that onGenerate reads from the monthlyPayment state from OverpaymentProjectionView.
    // However, React setState is async so if we call onChangePayment and then immediately onGenerate, it won't be updated.
    // Instead we can just trigger it if activeKey != 'custom' differently or let the parent pass it properly.
    // Actually, when user clicks a tab, we already call `onChangePayment`, so it's populated.
    onGenerate();
  };

  return (
    <div className="space-y-4">
      <p className="text-sm font-semibold text-dark-600 dark:text-gray-400">{t('mortgage.projection.statsHint')}</p>
      
      <div className="flex flex-wrap sm:flex-nowrap bg-dark-100/50 dark:bg-dark-800/50 p-1 rounded-xl">
        {ALL_TABS.map((key) => {
          const isActive = activeKey === key;
          return (
            <button
              key={key}
              type="button"
              onClick={() => handleTabClick(key)}
              className={`flex-1 min-w-[40%] sm:min-w-0 text-xs sm:text-sm font-medium py-2 px-1 sm:px-4 rounded-lg transition-colors ${
                isActive 
                  ? 'bg-white dark:bg-dark-700 text-primary-600 dark:text-primary-400 shadow-sm' 
                  : 'text-dark-500 dark:text-gray-400 hover:text-dark-700 dark:hover:text-gray-200'
              }`}
            >
              {periodLabel(key)}
            </button>
          );
        })}
      </div>

      <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-4 sm:p-5 flex flex-col gap-4">
        {activeKey !== 'custom' ? (
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div className="grid grid-cols-2 gap-4 flex-1">
              <div className="flex flex-col justify-end">
                <p className="text-xs text-dark-400 dark:text-gray-500 mb-1">{t('mortgage.projection.avgOverpayment')}</p>
                <p className="text-base font-bold text-dark-900 dark:text-gray-200">{formatCurrency(stats[activeKey].avgOverpayment)}</p>
              </div>
              <div className="flex flex-col justify-end">
                <p className="text-xs text-dark-400 dark:text-gray-500 mb-1">{t('mortgage.projection.avgTotal')}</p>
                <p className="text-lg font-black text-dark-900 dark:text-gray-200">{formatCurrency(stats[activeKey].avgTotal)}</p>
              </div>
            </div>
            <AppButton type="button" variant="primary" onClick={handleGenerateClick} className="w-full sm:w-auto shrink-0 rounded-xl" isLoading={generating}>
              {generating ? t('common.processing') : t('mortgage.projection.generateButton')}
            </AppButton>
          </div>
        ) : (
          <div className="flex flex-col sm:flex-row sm:items-end gap-3 justify-between">
            <div className="flex-1">
              <label className="block text-xs font-bold text-dark-500 dark:text-gray-400 mb-1" htmlFor="monthly-payment-input">
                {t('mortgage.projection.monthlyPaymentLabel')}
              </label>
              <div className="relative">
                <input
                  id="monthly-payment-input"
                  type="number"
                  min="0"
                  step="100"
                  value={monthlyPayment}
                  onChange={(event) => onChangePayment(event.target.value)}
                  onKeyDown={(event) => {
                    if (event.key === 'Enter') {
                      onGenerate();
                    }
                  }}
                  placeholder="0.00"
                  className="w-full px-3 py-2 text-lg font-bold rounded-xl border border-primary-600/30 dark:border-primary-500/20 bg-white/60 dark:bg-dark-900/60 text-dark-900 dark:text-gray-100 focus:outline-none focus:ring-2 focus:ring-primary-500/40"
                />
                <span className="absolute right-3 top-1/2 -translate-y-1/2 text-sm font-bold text-dark-400 dark:text-gray-500 pointer-events-none">PLN</span>
              </div>
            </div>
            <AppButton type="button" variant="primary" onClick={handleGenerateClick} className="w-full sm:w-auto shrink-0 rounded-xl" isLoading={generating} disabled={!monthlyPayment || parseFloat(monthlyPayment) <= 0}>
              {generating ? t('common.processing') : t('mortgage.projection.generateButton')}
            </AppButton>
          </div>
        )}
        {generateError && <ErrorAlert message={generateError} />}
      </div>
    </div>
  );
}
