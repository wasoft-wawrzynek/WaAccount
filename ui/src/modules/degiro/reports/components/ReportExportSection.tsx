import { useTranslation } from 'react-i18next';
import type { YearExportResult } from '../../../../api';

type ReportType = 'google' | 'excel';

type ReportExportSectionProps = {
  reportType: ReportType;
  loading: boolean;
  exporting: boolean;
  selectedYear: number | null;
  successMessage: string;
  googleResult: YearExportResult | null;
  onReportTypeChange: (type: ReportType) => void;
};

export function ReportExportSection({
  reportType,
  loading,
  exporting,
  selectedYear,
  successMessage,
  googleResult,
  onReportTypeChange,
}: ReportExportSectionProps) {
  const { t } = useTranslation();

  return (
    <section className="space-y-4 pt-6 border-t border-light-300 dark:border-dark-700">
      <p className="text-xs font-bold uppercase tracking-wide text-dark-900 dark:text-primary-400">
        {t('degiro.reports.typeLabel')}
      </p>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
        <button
          type="button"
          disabled={loading}
          onClick={() => onReportTypeChange('google')}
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
          onClick={() => onReportTypeChange('excel')}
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

      <button
        type="submit"
        disabled={loading || selectedYear === null}
        className="px-6 py-3 rounded-xl bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-bold shadow-xl shadow-primary-500/30 disabled:opacity-50 flex items-center justify-center gap-2"
      >
        {exporting && (
          <span className="relative inline-flex w-5 h-5">
            <span className="absolute inset-0 rounded-full border-2 border-black/20"></span>
            <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-black border-r-black animate-spin"></span>
          </span>
        )}
        <span>{exporting ? t('degiro.reports.generating') : t('degiro.reports.generateButton')}</span>
      </button>

      {exporting && (
        <p className="text-sm font-semibold text-dark-900 dark:text-gray-200">{t('degiro.reports.processingNotice')}</p>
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
    </section>
  );
}
