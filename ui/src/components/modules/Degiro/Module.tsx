import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { SegmentedSwitcher } from '../../SegmentedSwitcher';
import { DividendsTab } from './DividendsTab';
import { FeesTab } from './FeesTab';
import { ImportView } from './ImportView';
import { SalesTab } from './SalesTab';

type Tab = 'sales' | 'dividends' | 'fees';
type View = 'overview' | 'import';

export function Module() {
  const { t } = useTranslation();
  const [activeTab, setActiveTab] = useState<Tab>('sales');
  const [activeView, setActiveView] = useState<View>('overview');

  return (
    <div className="p-8 sm:p-12 space-y-8">
      {activeView === 'overview' && (
        <div className="space-y-4">
          <div className="flex items-center justify-between gap-4 flex-wrap">
            <SegmentedSwitcher
              value={activeTab}
              onChange={setActiveTab}
              options={[
                { value: 'sales', label: t('degiro.tabs.sales') },
                { value: 'dividends', label: t('degiro.tabs.dividends') },
                { value: 'fees', label: t('degiro.tabs.fees') },
              ]}
            />
            <button
              type="button"
              onClick={() => setActiveView('import')}
              className="px-6 py-3 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 font-bold text-sm text-light-700 dark:text-gray-300"
            >
              {t('degiro.import.openModal')}
            </button>
          </div>

          {activeTab === 'sales' && <SalesTab />}
          {activeTab === 'dividends' && <DividendsTab />}
          {activeTab === 'fees' && <FeesTab />}
        </div>
      )}

      {activeView === 'import' && <ImportView onBack={() => setActiveView('overview')} />}
    </div>
  );
}
