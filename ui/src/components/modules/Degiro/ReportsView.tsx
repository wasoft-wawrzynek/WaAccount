import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import {
  exportDegiroYearSummaryExcel,
  exportDegiroYearSummaryGoogle,
  type YearExportResult,
} from '../../../api';
import { getErrorMessage } from './helpers';

type ReportsViewProps = {
  onBack: () => void;
  onBusyChange: (busy: boolean) => void;
};

type ReportType = 'google' | 'excel';

const MIN_YEAR = 1900;
const MAX_YEAR = 3000;

export function ReportsView({ onBack, onBusyChange }: ReportsViewProps) {
  const { t } = useTranslation();
  const [reportType, setReportType] = useState<ReportType>('google');
  const [year, setYear] = useState<string>(new Date().getFullYear().toString());
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [successMessage, setSuccessMessage] = useState('');
  const [googleResult, setGoogleResult] = useState<YearExportResult | null>(null);

  useEffect(() => {
    onBusyChange(loading);

    return () => {
      onBusyChange(false);
    };
  }, [loading, onBusyChange]);

  const handleGenerate = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const parsedYear = Number.parseInt(year, 10);
    if (!Number.isInteger(parsedYear) || parsedYear < MIN_YEAR || parsedYear > MAX_YEAR) {
      setError(t('degiro.reports.invalidYear'));
      return;
    }

    setLoading(true);
    setError('');
    setSuccessMessage('');
    setGoogleResult(null);

    try {
      if (reportType === 'google') {
        const result = await exportDegiroYearSummaryGoogle(parsedYear);
        setGoogleResult(result);
        setSuccessMessage(t('degiro.reports.googleSuccess'));
      } else {
        const result = await exportDegiroYearSummaryExcel(parsedYear);
        setSuccessMessage(
          t('degiro.reports.excelSuccess', {
            fileName: result.fileName,
          })
        );
      }
    } catch (err) {
      setError(getErrorMessage(err, t));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="space-y-6" aria-busy={loading}>
      <div className="flex items-center justify-between gap-3 flex-wrap">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('degiro.reports.title')}
        </h2>
        <button
          type="button"
          onClick={onBack}
          disabled={loading}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg text-sm font-bold text-dark-700 dark:text-gray-300 hover:bg-light-200/70 dark:hover:bg-dark-700/60 transition-colors disabled:opacity-50"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
          {t('degiro.common.backToHistory')}
        </button>
      </div>

      <p className="text-sm text-light-700 dark:text-gray-400">{t('degiro.reports.hint')}</p>

      <form
        className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-5 bg-white/70 dark:bg-dark-900/60 space-y-6"
        onSubmit={handleGenerate}
      >
        <div className="space-y-3">
          <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400">
            {t('degiro.reports.typeLabel')}
          </p>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <button
              type="button"
              disabled={loading}
              onClick={() => setReportType('google')}
              className={`rounded-xl border-2 px-4 py-4 text-left transition-colors ${
                reportType === 'google'
                  ? 'border-primary-500 bg-primary-500/20 text-dark-900 dark:text-primary-300'
                  : 'border-light-300 dark:border-dark-700 text-dark-700 dark:text-gray-300 hover:bg-light-100/70 dark:hover:bg-dark-800/70'
              } disabled:opacity-50`}
            >
              <p className="font-bold">{t('degiro.reports.types.google')}</p>
              <p className="text-sm opacity-80">{t('degiro.reports.types.googleDescription')}</p>
            </button>

            <button
              type="button"
              disabled={loading}
              onClick={() => setReportType('excel')}
              className={`rounded-xl border-2 px-4 py-4 text-left transition-colors ${
                reportType === 'excel'
                  ? 'border-primary-500 bg-primary-500/20 text-dark-900 dark:text-primary-300'
                  : 'border-light-300 dark:border-dark-700 text-dark-700 dark:text-gray-300 hover:bg-light-100/70 dark:hover:bg-dark-800/70'
              } disabled:opacity-50`}
            >
              <p className="font-bold">{t('degiro.reports.types.excel')}</p>
              <p className="text-sm opacity-80">{t('degiro.reports.types.excelDescription')}</p>
            </button>
          </div>
        </div>

        <div className="space-y-2">
          <label
            htmlFor="degiro-report-year"
            className="block text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400"
          >
            {t('degiro.reports.yearLabel')}
          </label>
          <input
            id="degiro-report-year"
            type="number"
            min={MIN_YEAR}
            max={MAX_YEAR}
            value={year}
            disabled={loading}
            onChange={(event) => {
              setYear(event.target.value);
              setError('');
            }}
            className="w-full sm:max-w-xs px-5 py-3 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-xl focus:ring-4 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white placeholder-light-500 dark:placeholder-gray-500 transition-all duration-300 font-semibold"
          />
        </div>

        <button
          type="submit"
          disabled={loading}
          className="px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30 disabled:opacity-50 flex items-center justify-center gap-2"
        >
          {loading && (
            <span className="relative inline-flex w-5 h-5">
              <span className="absolute inset-0 rounded-full border-2 border-black/20"></span>
              <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-black border-r-black animate-spin"></span>
            </span>
          )}
          <span>
            {loading ? t('degiro.reports.generating') : t('degiro.reports.generateButton')}
          </span>
        </button>

        {loading && (
          <div className="px-5 py-4 rounded-xl border border-primary-600/30 dark:border-primary-500/30 bg-light-100/60 dark:bg-black/50 text-sm font-semibold text-dark-900 dark:text-gray-200">
            {t('degiro.reports.processingNotice')}
          </div>
        )}

        {error && (
          <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl text-sm font-semibold text-red-700 dark:text-red-300">
            {error}
          </div>
        )}

        {successMessage && (
          <div className="space-y-3">
            <div className="p-4 bg-green-100/60 dark:bg-green-500/10 border-2 border-green-400/50 dark:border-green-500/50 rounded-xl text-sm font-semibold text-green-700 dark:text-green-300">
              {successMessage}
            </div>

            {googleResult?.spreadsheetUrl && (
              <a
                href={googleResult.spreadsheetUrl}
                target="_blank"
                rel="noreferrer"
                className="inline-flex items-center gap-2 px-5 py-3 rounded-xl bg-light-200/80 dark:bg-dark-700/80 text-dark-800 dark:text-gray-200 font-bold hover:bg-light-300/80 dark:hover:bg-dark-600/80 transition-colors"
              >
                {t('degiro.reports.openGoogleSheet')}
              </a>
            )}
          </div>
        )}
      </form>
    </div>
  );
}