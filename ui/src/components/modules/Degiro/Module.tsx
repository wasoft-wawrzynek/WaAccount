import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { createPortal } from 'react-dom';
import { importDegiroCsv } from '../../../api/index';
import { SegmentedSwitcher } from '../../SegmentedSwitcher';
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
      setError(t('degiro.import.fileRequired'));
      return;
    }

    setImportLoading(true);
    setError('');
    setImportResult('');

    try {
      const result = await importDegiroCsv({ file });
      setImportResult(
        t('degiro.import.summary', {
          transactionsImported: result.transactionsImported,
          purchaseLotsCreated: result.purchaseLotsCreated,
          lotAllocationsCreated: result.lotAllocationsCreated,
        })
      );
    } catch (err) {
      if (err instanceof Error && err.message) {
        setError(err.message);
      } else {
        setError(t('common.error'));
      }
    } finally {
      setImportLoading(false);
    }
  };

  return (
    <div className="p-8 sm:p-12 space-y-8">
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
            onClick={() => setIsImportModalOpen(true)}
            className="px-6 py-3 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 font-bold text-sm text-light-700 dark:text-gray-300 disabled:opacity-50"
          >
            {t('degiro.import.openModal')}
          </button>
        </div>

        {activeTab === 'sales' && <SalesTab />}
        {activeTab === 'dividends' && <DividendsTab />}
        {activeTab === 'fees' && <FeesTab />}
      </div>

      {isImportModalOpen && createPortal(
        <div className="fixed inset-0 z-[9999] flex items-center justify-center p-4 bg-black/40 backdrop-blur-sm overflow-y-auto">
          <div
            className="relative w-full max-w-2xl rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-6 bg-white/95 dark:bg-dark-900/95 shadow-2xl space-y-4 my-auto"
            aria-busy={importLoading}
          >
            {importLoading && (
              <div className="absolute inset-0 z-20 rounded-2xl bg-white/70 dark:bg-dark-900/70 backdrop-blur-sm flex items-center justify-center p-6">
                <div className="flex items-center gap-3 px-5 py-4 rounded-xl border border-primary-600/30 dark:border-primary-500/30 bg-light-100/60 dark:bg-black/50">
                  <span className="relative inline-flex w-6 h-6">
                    <span className="absolute inset-0 rounded-full border-2 border-primary-500/30"></span>
                    <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-primary-500 border-r-primary-400 animate-spin"></span>
                  </span>
                  <span className="text-sm font-semibold text-dark-900 dark:text-gray-200">{t('degiro.import.processingNotice')}</span>
                </div>
              </div>
            )}

            <div className="flex items-center justify-between gap-3">
              <h2 className="text-xl font-black text-dark-900 dark:text-primary-400">{t('degiro.import.title')}</h2>
              <button
                type="button"
                onClick={() => setIsImportModalOpen(false)}
                disabled={importLoading}
                className="px-4 py-2 rounded-lg text-sm font-bold text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60 transition-colors"
              >
                {t('degiro.import.closeModal')}
              </button>
            </div>

            <p className="text-sm text-light-700 dark:text-gray-400">{t('degiro.import.hint')}</p>

            <div className="flex flex-col sm:flex-row gap-4 sm:items-center">
              <input
                type="file"
                accept=".csv,text/csv"
                disabled={importLoading}
                onChange={(e) => setFile(e.target.files?.[0] ?? null)}
                className="block w-full text-sm text-dark-700 dark:text-gray-300 file:mr-4 file:py-3 file:px-4 file:rounded-lg file:border-0 file:bg-light-200 dark:file:bg-dark-700 file:text-dark-800 dark:file:text-gray-200 file:font-semibold hover:file:bg-light-300 dark:hover:file:bg-dark-600"
              />
              <button
                type="button"
                onClick={handleImport}
                disabled={importLoading}
                className="px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30 disabled:opacity-50"
              >
                {importLoading ? t('common.processing') : t('degiro.import.button')}
              </button>
            </div>

            {importResult && (
              <div className="p-4 bg-green-100/60 dark:bg-green-500/10 border-2 border-green-400/50 dark:border-green-500/50 rounded-xl text-green-800 dark:text-green-300 font-semibold">
                {importResult}
              </div>
            )}
          </div>
        </div>,
        document.body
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
