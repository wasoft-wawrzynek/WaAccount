import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getDegiroPitYearSummaries, type PitYearSummary } from '../../../api';
import { AppSelect } from '../../../components/ui/AppSelect';
import { getErrorMessage } from '../shared/helpers';
import { PitValuesSection } from './components/PitValuesSection';
import { ReportExportModal } from './components/ReportExportModal';

type ReportsViewProps = {
  onBack: () => void;
  onBusyChange: (busy: boolean) => void;
};

export function ReportsView({ onBack, onBusyChange }: ReportsViewProps) {
  const { t } = useTranslation();
  const [yearSummaries, setYearSummaries] = useState<PitYearSummary[]>([]);
  const [selectedYear, setSelectedYear] = useState<number | null>(null);
  const [loadingSummaries, setLoadingSummaries] = useState(true);
  const [error, setError] = useState('');

  const loading = loadingSummaries;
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
        <div className="flex flex-col sm:flex-row sm:items-center gap-3 sm:gap-4 w-full sm:w-auto">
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
            }}
            options={yearSummaries.map((s) => ({ value: s.year, label: String(s.year) }))}
            fullWidth={false}
            className="w-full sm:w-auto sm:max-w-xs"
          />
        </div>

        <ReportExportModal selectedYear={selectedYear} disabled={loading} />
      </div>

      {error && (
        <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl text-sm font-semibold text-red-700 dark:text-red-300">
          {error}
        </div>
      )}

      <PitValuesSection loading={loadingSummaries} summary={selectedYearSummary} />
    </div>
  );
}
