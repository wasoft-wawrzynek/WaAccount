import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { importDegiroCsv } from '../../../api/index';
import { DividendsTab } from './DividendsTab';
import { FeesTab } from './FeesTab';
import { SalesTab } from './SalesTab';

type Tab = 'sales' | 'dividends' | 'fees';

export function Module() {
  const { t } = useTranslation();
  const [file, setFile] = useState<File | null>(null);
  const [importLoading, setImportLoading] = useState<boolean>(false);
  const [importResult, setImportResult] = useState<string>('');
  const [error, setError] = useState<string>('');
  const [isImportModalOpen, setIsImportModalOpen] = useState<boolean>(false);
  const [activeTab, setActiveTab] = useState<Tab>('sales');

  const handleImport = async () => {
    if (!file) {
      setError(t('degiroFileRequired'));
      return;
    }

    setImportLoading(true);
    setError('');
    setImportResult('');

    try {
      const result = await importDegiroCsv({ file });
      setImportResult(
        t('degiroImportSummary', {
          transactionsImported: result.transactionsImported,
          purchaseLotsCreated: result.purchaseLotsCreated,
          lotAllocationsCreated: result.lotAllocationsCreated,
        })
      );
    } catch (err) {
      if (err instanceof Error && err.message) {
        setError(err.message);
      } else {
        setError(t('error'));
      }
    } finally {
      setImportLoading(false);
    }
  };

  const tabClassName = (tab: Tab): string =>
    `px-5 py-2.5 rounded-xl border text-sm font-bold transition-colors ${
      activeTab === tab
        ? 'bg-primary-500/20 border-primary-500/50 text-dark-900 dark:text-primary-300'
        : 'bg-white/40 dark:bg-dark-800/50 border-primary-600/20 dark:border-primary-500/20 text-light-700 dark:text-gray-300 hover:border-primary-600/50 dark:hover:border-primary-500/40'
    }`;

  return (
    <div className="p-8 sm:p-12 space-y-8">
      <div className="space-y-4">
        <div className="flex items-center justify-between gap-4 flex-wrap">
          <div className="flex items-center gap-2 flex-wrap">
            <button type="button" onClick={() => setActiveTab('sales')} className={tabClassName('sales')}>
              {t('degiroTabSales')}
            </button>
            <button type="button" onClick={() => setActiveTab('dividends')} className={tabClassName('dividends')}>
              {t('degiroTabDividends')}
            </button>
            <button type="button" onClick={() => setActiveTab('fees')} className={tabClassName('fees')}>
              {t('degiroTabFees')}
            </button>
          </div>
          <button
            type="button"
            onClick={() => setIsImportModalOpen(true)}
            className="px-6 py-3 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 font-bold text-sm text-light-700 dark:text-gray-300 disabled:opacity-50"
          >
            {t('degiroOpenImportModal')}
          </button>
        </div>

        {activeTab === 'sales' && <SalesTab />}
        {activeTab === 'dividends' && <DividendsTab />}
        {activeTab === 'fees' && <FeesTab />}
      </div>

      {isImportModalOpen && (
        <div className="fixed inset-0 z-[9999] flex items-center justify-center p-4 bg-black/40 backdrop-blur-sm overflow-y-auto">
          <div className="w-full max-w-2xl rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-6 bg-white/95 dark:bg-dark-900/95 shadow-2xl space-y-4 my-auto">
            <div className="flex items-center justify-between gap-3">
              <h2 className="text-xl font-black text-dark-900 dark:text-primary-400">{t('degiroImportTitle')}</h2>
              <button
                type="button"
                onClick={() => setIsImportModalOpen(false)}
                className="px-4 py-2 rounded-lg text-sm font-bold text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60 transition-colors"
              >
                {t('degiroCloseModal')}
              </button>
            </div>

            <p className="text-sm text-light-700 dark:text-gray-400">{t('degiroImportHint')}</p>

            <div className="flex flex-col sm:flex-row gap-4 sm:items-center">
              <input
                type="file"
                accept=".csv,text/csv"
                onChange={(e) => setFile(e.target.files?.[0] ?? null)}
                className="block w-full text-sm text-dark-700 dark:text-gray-300 file:mr-4 file:py-3 file:px-4 file:rounded-lg file:border-0 file:bg-light-200 dark:file:bg-dark-700 file:text-dark-800 dark:file:text-gray-200 file:font-semibold hover:file:bg-light-300 dark:hover:file:bg-dark-600"
              />
              <button
                type="button"
                onClick={handleImport}
                disabled={importLoading}
                className="px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30 disabled:opacity-50"
              >
                {importLoading ? t('processing') : t('degiroImportButton')}
              </button>
            </div>

            {importResult && (
              <div className="p-4 bg-green-100/60 dark:bg-green-500/10 border-2 border-green-400/50 dark:border-green-500/50 rounded-xl text-green-800 dark:text-green-300 font-semibold">
                {importResult}
              </div>
            )}
          </div>
        </div>
      )}

      {error && (
        <div className="p-6 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 backdrop-blur-sm rounded-2xl animate-in fade-in slide-in-from-top-4 duration-500">
          <div className="flex items-start gap-4">
            <svg className="w-6 h-6 text-red-600 dark:text-red-400 flex-shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
            <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
          </div>
        </div>
      )}
    </div>
  );
}
