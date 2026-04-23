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
      <div className="flex items-start sm:items-center justify-between gap-3">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('degiro.reports.title')}
        </h2>
        <button
          type="button"
          onClick={onBack}
          disabled={loading}
          aria-label={t('degiro.common.backToHistory')}
          className="shrink-0 inline-flex items-center justify-center gap-2 h-10 px-3 sm:px-4 rounded-lg border border-light-400/80 dark:border-dark-500 text-dark-700 dark:text-gray-200 bg-white/80 dark:bg-dark-800/80 hover:bg-light-100 dark:hover:bg-dark-700 transition-colors disabled:opacity-50"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
          <span className="hidden sm:inline text-sm font-bold">{t('degiro.common.backToHistory')}</span>
        </button>
      </div>

      <p className="text-sm text-light-700 dark:text-gray-400">{t('degiro.reports.hint')}</p>

      <div className="flex flex-col gap-3">
        <label
          htmlFor="degiro-report-year"
          className="block font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400"
        >
          {t('degiro.reports.yearLabel')}
        </label>

        <div className="flex w-full items-stretch justify-between gap-3">
          <label
            htmlFor="degiro-report-year"
            className="sr-only"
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
            className="w-28"
          />

          <ReportExportModal
            selectedYear={selectedYear}
            disabled={loading}
            triggerClassName="h-11"
          />
        </div>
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
