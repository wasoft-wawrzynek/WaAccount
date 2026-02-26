import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { SegmentedSwitcher } from '../../SegmentedSwitcher';
import { HistoryView } from './HistoryView';
import { ImportView } from './ImportView';
import { ReportsView } from './ReportsView';

type View = 'history' | 'import' | 'reports';

export function Module() {
  const { t } = useTranslation();
  const [activeView, setActiveView] = useState<View>('history');

  return (
    <div className="p-8 sm:p-12 space-y-8">
      <div className="space-y-4">
        <SegmentedSwitcher
          value={activeView}
          onChange={setActiveView}
          options={[
            { value: 'history', label: t('degiro.views.history') },
            { value: 'import', label: t('degiro.views.import') },
            { value: 'reports', label: t('degiro.views.reports') },
          ]}
        />

        {activeView === 'history' && <HistoryView />}
        {activeView === 'import' && <ImportView onBack={() => setActiveView('history')} />}
        {activeView === 'reports' && <ReportsView />}
      </div>
    </div>
  );
}
