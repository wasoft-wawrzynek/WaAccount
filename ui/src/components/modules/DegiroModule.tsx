import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { importDegiroCsv, getDegiroSales } from '../../api/index';
import type { SaleDetailsResponse, ApiError } from '../../api/index';

export function DegiroModule() {
  const { t } = useTranslation();
  const [file, setFile] = useState<File | null>(null);
  const [importLoading, setImportLoading] = useState<boolean>(false);
  const [salesLoading, setSalesLoading] = useState<boolean>(false);
  const [importResult, setImportResult] = useState<string>('');
  const [salesResult, setSalesResult] = useState<SaleDetailsResponse[] | null>(null);
  const [error, setError] = useState<string>('');

  const getErrorMessage = (err: unknown): string => {
    if (err instanceof Error && err.message) {
      return err.message;
    }

    const apiError = err as ApiError;
    return apiError.message || t('error');
  };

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
      setError(getErrorMessage(err));
    } finally {
      setImportLoading(false);
    }
  };

  const handleLoadSales = async () => {
    setSalesLoading(true);
    setError('');
    setSalesResult(null);

    try {
      const result = await getDegiroSales();
      setSalesResult(result);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSalesLoading(false);
    }
  };

  return (
    <div className="p-8 sm:p-12 space-y-8">
      <div className="space-y-4">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{t('degiroImportTitle')}</h2>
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

      <div className="space-y-4">
        <div className="flex items-center justify-between gap-4 flex-wrap">
          <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{t('degiroSalesTitle')}</h2>
          <button
            type="button"
            onClick={handleLoadSales}
            disabled={salesLoading}
            className="px-6 py-3 rounded-xl bg-white/40 dark:bg-dark-800/50 backdrop-blur-sm shadow-lg border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 hover:bg-light-200/50 dark:hover:bg-dark-700/50 transition-all duration-300 font-bold text-sm text-light-700 dark:text-gray-300 disabled:opacity-50"
          >
            {salesLoading ? t('checking') : t('degiroLoadSalesButton')}
          </button>
        </div>

        {salesResult && (
          <div className="bg-light-100/50 dark:bg-black/60 border-2 border-primary-600/30 dark:border-primary-500/30 backdrop-blur-sm rounded-2xl p-6 overflow-x-auto">
            <pre className="text-sm text-dark-700 dark:text-primary-300/90 font-mono leading-relaxed">
              {JSON.stringify(salesResult, null, 2)}
            </pre>
          </div>
        )}
      </div>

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
