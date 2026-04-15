import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  exportDegiroYearSummaryExcel,
  exportDegiroYearSummaryGoogle,
  getDegiroPitYearSummaries,
  type PitYearSummary,
  type YearExportResult,
} from '../../../api';
import { AppSelect } from '../../../components/ui/AppSelect';
import { getErrorMessage } from '../shared/helpers';
import { PitValuesSection } from './components/PitValuesSection';

type ReportsViewProps = {
  onBack: () => void;
  onBusyChange: (busy: boolean) => void;
};

export function ReportsView({ onBack, onBusyChange }: ReportsViewProps) {
  const { t } = useTranslation();
  const [yearSummaries, setYearSummaries] = useState<PitYearSummary[]>([]);
  const [selectedYear, setSelectedYear] = useState<number | null>(null);
  const [loadingSummaries, setLoadingSummaries] = useState(true);
  const [exporting, setExporting] = useState(false);
  const [error, setError] = useState('');
  const [successMessage, setSuccessMessage] = useState('');
  const [googleResult, setGoogleResult] = useState<YearExportResult | null>(null);

  const loading = loadingSummaries || exporting;
  const selectedYearSummary =
    selectedYear === null ? null : yearSummaries.find((s) => s.year === selectedYear) ?? null;

  useEffect(() => {
    let isMounted = true;

    const loadYearSummaries = async () => {
      setLoadingSummaries(true);
      setError('');

      try {
        const summaries = await getDegiroPitYearSummaries();

        if (!isMounted) {
          return;
        }

        setYearSummaries(summaries);
        setSelectedYear(summaries[0]?.year ?? null);
      } catch (err) {
        if (!isMounted) {
          return;
        }

        setError(getErrorMessage(err, t));
      } finally {
        if (isMounted) {
          setLoadingSummaries(false);
        }
      }
    };

    void loadYearSummaries();

    return () => {
      isMounted = false;
    };
  }, [t]);

  useEffect(() => {
    onBusyChange(loading);

    return () => {
      onBusyChange(false);
    };
  }, [loading, onBusyChange]);

  const handleExport = async (type: 'google' | 'excel') => {
    if (selectedYear === null) {
      return;
    }

    setExporting(true);
    setError('');
    setSuccessMessage('');
    setGoogleResult(null);

    try {
      if (type === 'google') {
        const result = await exportDegiroYearSummaryGoogle(selectedYear);
        setGoogleResult(result);
        setSuccessMessage(t('degiro.reports.googleSuccess'));
      } else {
        const result = await exportDegiroYearSummaryExcel(selectedYear);
        setSuccessMessage(t('degiro.reports.excelSuccess', { fileName: result.fileName }));
      }
    } catch (err) {
      setError(getErrorMessage(err, t));
    } finally {
      setExporting(false);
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

      <div className="flex items-end justify-between gap-4 flex-wrap">
        <div className="flex flex-row items-center gap-4">
          <label
            htmlFor="degiro-report-year"
            className="block font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400"
          >
            {t('degiro.reports.yearLabel')}
          </label>
          <AppSelect
            id="degiro-report-year"
            value={selectedYear ?? ''}
            disabled={loading || yearSummaries.length === 0}
            onChange={(val) => {
              setSelectedYear(Number.parseInt(val, 10));
              setError('');
              setSuccessMessage('');
              setGoogleResult(null);
            }}
            options={yearSummaries.map((s) => ({ value: s.year, label: String(s.year) }))}
            fullWidth={false}
            className="sm:max-w-xs"
          />
        </div>

        <div className="flex items-center gap-2 pb-0.5">
          <button
            type="button"
            disabled={loading || selectedYear === null}
            onClick={() => handleExport('google')}
            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg text-sm font-bold bg-primary-500/15 hover:bg-primary-500/25 text-dark-900 dark:text-primary-300 border border-primary-500/30 transition-colors disabled:opacity-50"
          >
            {exporting ? (
              <span className="relative inline-flex w-3.5 h-3.5">
                <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-current border-r-current animate-spin" />
              </span>
            ) : (
              <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 10h18M3 6h18M3 14h10m-4 4h4" />
              </svg>
            )}
            {t('degiro.reports.types.google')}
          </button>

          <button
            type="button"
            disabled={loading || selectedYear === null}
            onClick={() => handleExport('excel')}
            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg text-sm font-bold bg-light-200/80 hover:bg-light-300/80 dark:bg-dark-700/60 dark:hover:bg-dark-600/60 text-dark-800 dark:text-gray-200 border border-light-300 dark:border-dark-600 transition-colors disabled:opacity-50"
          >
            {exporting ? (
              <span className="relative inline-flex w-3.5 h-3.5">
                <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-current border-r-current animate-spin" />
              </span>
            ) : (
              <svg className="w-3.5 h-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-4l-4 4m0 0l-4-4m4 4V4" />
              </svg>
            )}
            {t('degiro.reports.types.excel')}
          </button>
        </div>
      </div>

      {exporting && (
        <p className="text-sm font-semibold text-dark-900 dark:text-gray-200">
          {t('degiro.reports.processingNotice')}
        </p>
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

      {error && (
        <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl text-sm font-semibold text-red-700 dark:text-red-300">
          {error}
        </div>
      )}

      <PitValuesSection loading={loadingSummaries} summary={selectedYearSummary} />
    </div>
  );
}
