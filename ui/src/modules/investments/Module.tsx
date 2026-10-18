import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { AnalysisScreen } from './analysis/AnalysisScreen';
import { SetupScreen } from './setup/SetupScreen';
import { TransferDialog as SetupTransferDialog } from './setup/transfers/TransferDialog';

export function Module() {
  const { t } = useTranslation();
  const [mode, setMode] = useState<'analysis' | 'config'>('analysis');
  const [showTransferDialog, setShowTransferDialog] = useState(false);
  const [transferDoneMarker, setTransferDoneMarker] = useState(0);

  const activeItemClass =
    'flex items-center gap-1.5 px-2.5 sm:px-3 py-1.5 rounded-lg bg-primary-500 text-black shadow-sm shadow-primary-500/30 text-xs sm:text-sm font-bold transition-all duration-200';
  const inactiveItemClass =
    'flex items-center gap-1.5 px-2.5 sm:px-3 py-1.5 rounded-lg text-dark-500 dark:text-gray-400 hover:text-dark-900 dark:hover:text-gray-200 text-xs sm:text-sm font-semibold transition-colors duration-150';

  const analysisIcon = (
    <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
    </svg>
  );
  const configIcon = (
    <svg className="w-4 h-4 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
    </svg>
  );

  const isAnalysis = mode === 'analysis';
  const isConfig = mode === 'config';

  const header = (
    <div className="flex items-center gap-3 mb-4">
      <h2 className="text-xl font-black text-dark-900 dark:text-primary-400 flex-1 truncate min-w-0">
        {t('investments.title')}
      </h2>
      <div className="flex items-center gap-2 flex-shrink-0">
        {isConfig && (
          <div className="mr-2">
            <button
              type="button"
              onClick={() => setShowTransferDialog(true)}
              className="flex items-center gap-2 rounded-xl bg-dark-900 px-3 py-2 text-sm font-bold text-white dark:bg-primary-500 dark:text-black"
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M7 16V4m0 0L3 8m4-4l4 4m6 0v12m0 0l4-4m-4 4l-4-4" />
              </svg>
              {t('investments.transfer.title')}
            </button>
          </div>
        )}
        <div className="flex p-1 rounded-xl bg-light-100/70 dark:bg-black/50 border border-primary-600/20 dark:border-primary-500/20">
          <button type="button" onClick={() => setMode('analysis')} className={isAnalysis ? activeItemClass : inactiveItemClass} title={t('investments.mode.analysis')}>
            {analysisIcon}
            <span className="hidden sm:inline">{t('investments.mode.analysis')}</span>
          </button>
          <button type="button" onClick={() => setMode('config')} className={isConfig ? activeItemClass : inactiveItemClass} title={t('investments.mode.config')}>
            {configIcon}
            <span className="hidden sm:inline">{t('investments.mode.config')}</span>
          </button>
        </div>
      </div>
    </div>
  );

  return (
    <div>
      {header}
      {mode === 'analysis' ? <AnalysisScreen /> : <SetupScreen transferDoneMarker={transferDoneMarker} />}
      {showTransferDialog && (
        <SetupTransferDialog
          onDone={() => { setShowTransferDialog(false); setTransferDoneMarker(m => m + 1); }}
          onClose={() => setShowTransferDialog(false)}
        />
      )}
    </div>
  );
}
