import { useTranslation } from 'react-i18next';
import type { ImportDegiroCsvStatusResponse } from '../../../api';

interface Props {
  importStatus: ImportDegiroCsvStatusResponse | null;
}

export function ImportProgressCard({ importStatus }: Props) {
  const { t } = useTranslation();
  const progressPercent = importStatus?.percentage ?? 0;
  const totalRows = importStatus?.totalRows ?? 0;
  const processedRows = importStatus?.processedRows ?? 0;

  return (
    <div className="flex items-center gap-3 px-5 py-4 rounded-xl border border-primary-600/30 dark:border-primary-500/30 bg-light-100/60 dark:bg-black/50">
      <span className="relative inline-flex w-6 h-6">
        <span className="absolute inset-0 rounded-full border-2 border-primary-500/30" />
        <span className="absolute inset-0 rounded-full border-2 border-transparent border-t-primary-500 border-r-primary-400 animate-spin" />
      </span>
      <div className="w-full space-y-2">
        <div className="flex items-center justify-between gap-2">
          <span className="text-sm font-semibold text-dark-900 dark:text-gray-200">
            {t('degiro.import.processingNotice')}
          </span>
          <span className="text-sm font-bold text-dark-900 dark:text-gray-200">
            {progressPercent}%
          </span>
        </div>
        <div className="h-2 w-full rounded-full bg-light-300/80 dark:bg-dark-700/80 overflow-hidden">
          <div
            className="h-full bg-primary-500 transition-all duration-300"
            style={{ width: `${progressPercent}%` }}
          />
        </div>
        <p className="text-xs text-light-700 dark:text-gray-400">
          {totalRows > 0
            ? t('degiro.import.progress', { processedRows, totalRows })
            : t('degiro.import.progressPreparing')}
        </p>
      </div>
    </div>
  );
}
