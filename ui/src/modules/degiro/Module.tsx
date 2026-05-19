import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { HistoryView } from './history/HistoryView';
import { ImportView } from './import/ImportView';
import { ReportsView } from './reports/ReportsView';

type View = 'history' | 'import' | 'reports';

export function Module() {
  const { t } = useTranslation();
  const [activeView, setActiveView] = useState<View>('history');
  const [reportsBusy, setReportsBusy] = useState(false);

  const openImportView = () => {
    if (reportsBusy) {
      return;
    }

    setActiveView('import');
  };

  const openReportsView = () => {
    if (reportsBusy) {
      return;
    }

    setActiveView('reports');
  };

  return (
    <div className="p-3 sm:p-8 md:p-12 space-y-8">
      <div className="space-y-4">
        {activeView === 'history' && (
          <HistoryView
            actionsRight={(
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={openImportView}
                  title={t('degiro.views.import')}
                  aria-label={t('degiro.views.import')}
                  className="w-11 h-11 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 flex items-center justify-center text-light-700 dark:text-gray-300"
                >
                  <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M4 16v2a2 2 0 002 2h12a2 2 0 002-2v-2M7 10l5 5m0 0l5-5m-5 5V3" />
                  </svg>
                </button>

                <button
                  type="button"
                  onClick={openReportsView}
                  title={t('degiro.views.reports')}
                  aria-label={t('degiro.views.reports')}
                  className="w-11 h-11 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 flex items-center justify-center text-light-700 dark:text-gray-300"
                >
                  <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M9 17v-6m3 6v-3m3 3V7m5 10a2 2 0 01-2 2H6a2 2 0 01-2-2V7a2 2 0 012-2h12a2 2 0 012 2v10z" />
                  </svg>
                </button>
              </div>
            )}
          />
        )}
        {activeView === 'import' && <ImportView onBack={() => setActiveView('history')} />}
        {activeView === 'reports' && (
          <ReportsView
            onBack={() => setActiveView('history')}
            onBusyChange={setReportsBusy}
          />
        )}
      </div>
    </div>
  );
}
