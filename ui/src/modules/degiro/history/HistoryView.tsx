import { useState } from 'react';
import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { TabStrip } from '../../../components/TabStrip';
import { DividendsTab } from './tabs/DividendsTab';
import { FeesTab } from './tabs/FeesTab';
import { SalesTab } from './tabs/SalesTab';

type Tab = 'sales' | 'dividends' | 'fees';

type HistoryViewProps = {
  actionsRight?: ReactNode;
};

export function HistoryView({ actionsRight }: HistoryViewProps) {
  const { t } = useTranslation();
  const [activeTab, setActiveTab] = useState<Tab>('sales');

  return (
    <div className="space-y-4">
      <div className="flex items-end justify-between gap-4">
        <TabStrip
          value={activeTab}
          onChange={setActiveTab}
          options={[
            { value: 'sales', label: t('degiro.tabs.sales') },
            { value: 'dividends', label: t('degiro.tabs.dividends') },
            { value: 'fees', label: t('degiro.tabs.fees') },
          ]}
          className="flex-1"
        />
        {actionsRight && <div className="flex-shrink-0 pb-px">{actionsRight}</div>}
      </div>

      {activeTab === 'sales' && <SalesTab />}
      {activeTab === 'dividends' && <DividendsTab />}
      {activeTab === 'fees' && <FeesTab />}
    </div>
  );
}