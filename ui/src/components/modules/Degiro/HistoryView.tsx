import { useState } from 'react';
import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { SegmentedSwitcher } from '../../SegmentedSwitcher';
import { DividendsTab } from './DividendsTab';
import { FeesTab } from './FeesTab';
import { SalesTab } from './SalesTab';

type Tab = 'sales' | 'dividends' | 'fees';

type HistoryViewProps = {
  actionsRight?: ReactNode;
};

export function HistoryView({ actionsRight }: HistoryViewProps) {
  const { t } = useTranslation();
  const [activeTab, setActiveTab] = useState<Tab>('sales');

  return (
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
        {actionsRight}
      </div>

      {activeTab === 'sales' && <SalesTab />}
      {activeTab === 'dividends' && <DividendsTab />}
      {activeTab === 'fees' && <FeesTab />}
    </div>
  );
}