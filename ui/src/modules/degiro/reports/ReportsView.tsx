import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import {
  exportDegiroYearSummaryExcel,
  exportDegiroYearSummaryGoogle,
  getDegiroPitYearSummaries,
  type PitYearSummary,
  type YearExportResult,
} from '../../../api';
import { getErrorMessage } from '../shared/helpers';
import { PitValuesSection } from './components/PitValuesSection';
import { ReportExportSection } from './components/ReportExportSection';

type ReportsViewProps = {
  onBack: () => void;
  onBusyChange: (busy: boolean) => void;
};

type ReportType = 'google' | 'excel';

export function ReportsView({ onBack, onBusyChange }: ReportsViewProps) {
  const { t } = useTranslation();
  const [reportType, setReportType] = useState<ReportType>('google');
  const [yearSummaries, setYearSummaries] = useState<PitYearSummary[]>([]);
  const [selectedYear, setSelectedYear] = useState<number | null>(null);
  const [loadingSummaries, setLoadingSummaries] = useState(true);
  const [exporting, setExporting] = useState(false);
  const [error, setError] = useState('');
  const [successMessage, setSuccessMessage] = useState('');
  const [googleResult, setGoogleResult] = useState<YearExportResult | null>(null);

  const loading = loadingSummaries || exporting;
  const selectedYearSummary =
    selectedYear === null ? null : yearSummaries.find((summary) => summary.year === selectedYear) ?? null;
  const calculatedTaxDeductibleCosts =
    selectedYearSummary === null
      ? null
      : selectedYearSummary.salesCostPln + selectedYearSummary.transactionFeesPln;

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

  const handleGenerate = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (selectedYear === null) {
      setError(t('degiro.reports.noYearsAvailable'));
      return;
    }

    setExporting(true);
    setError('');
    setSuccessMessage('');
    setGoogleResult(null);

    try {
      if (reportType === 'google') {
        const result = await exportDegiroYearSummaryGoogle(selectedYear);
        setGoogleResult(result);
        setSuccessMessage(t('degiro.reports.googleSuccess'));
      } else {
        const result = await exportDegiroYearSummaryExcel(selectedYear);
        setSuccessMessage(
          t('degiro.reports.excelSuccess', {
            fileName: result.fileName,
          })
        );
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

      <form
        className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 p-5 bg-white/70 dark:bg-dark-900/60 space-y-6"
        onSubmit={handleGenerate}
      >
        <div className="space-y-2">
          <label
            htmlFor="degiro-report-year"
            className="block text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400"
          >
            {t('degiro.reports.yearLabel')}
          </label>
          <select
            id="degiro-report-year"
            value={selectedYear ?? ''}
            disabled={loading || yearSummaries.length === 0}
            onChange={(event) => {
              setSelectedYear(Number.parseInt(event.target.value, 10));
              setError('');
              setSuccessMessage('');
              setGoogleResult(null);
            }}
            className="w-full sm:max-w-xs px-5 py-3 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-xl focus:ring-4 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white transition-all duration-300 font-semibold disabled:opacity-50"
          >
            {yearSummaries.map((summary) => (
              <option key={summary.year} value={summary.year}>
                {summary.year}
              </option>
            ))}
          </select>
        </div>

        <PitValuesSection
          loading={loadingSummaries}
          summary={selectedYearSummary}
          calculatedTaxDeductibleCosts={calculatedTaxDeductibleCosts}
        />

        <ReportExportSection
          reportType={reportType}
          loading={loading}
          exporting={exporting}
          selectedYear={selectedYear}
          successMessage={successMessage}
          googleResult={googleResult}
          onReportTypeChange={setReportType}
        />

        {error && (
          <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl text-sm font-semibold text-red-700 dark:text-red-300">
            {error}
          </div>
        )}
      </form>
    </div>
  );
}