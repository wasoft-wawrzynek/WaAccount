import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  exportDegiroYearSummaryExcel,
  exportDegiroYearSummaryGoogle,
  type YearExportResult,
} from '../../../../api';
import { AppButton } from '../../../../components/ui/AppButton';
import { getErrorMessage } from '../../shared/helpers';

type ReportExportModalProps = {
  selectedYear: number | null;
  disabled?: boolean;
  triggerClassName?: string;
};

type ExportType = 'google' | 'excel';

export function ReportExportModal({ selectedYear, disabled = false, triggerClassName = '' }: ReportExportModalProps) {
  const { t } = useTranslation();
  const [open, setOpen] = useState(false);
  const [selectedExportType, setSelectedExportType] = useState<ExportType | null>(null);
  const [exporting, setExporting] = useState(false);
  const [error, setError] = useState('');
  const [successMessage, setSuccessMessage] = useState('');
  const [googleResult, setGoogleResult] = useState<YearExportResult | null>(null);

  useEffect(() => {
    if (!open) {
      return undefined;
    }

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !exporting) {
        setOpen(false);
      }
    };

    document.addEventListener('keydown', handleKeyDown);

    return () => {
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [exporting, open]);

  const resetState = () => {
    setError('');
    setSuccessMessage('');
    setGoogleResult(null);
  };

  const showGoogleSuccessState = Boolean(successMessage && googleResult?.spreadsheetUrl);

  const openModal = () => {
    resetState();
    setSelectedExportType(null);
    setOpen(true);
  };

  const closeModal = () => {
    if (exporting) {
      return;
    }

    setOpen(false);
    setSelectedExportType(null);
    resetState();
  };

  const handleExport = async () => {
    if (selectedYear === null || selectedExportType === null) {
      return;
    }

    setExporting(true);
    resetState();

    try {
      if (selectedExportType === 'google') {
        const result = await exportDegiroYearSummaryGoogle(selectedYear);
        setGoogleResult(result);
        setSuccessMessage(t('degiro.reports.googleSuccess'));
      } else {
        await exportDegiroYearSummaryExcel(selectedYear);
        setOpen(false);
        setSelectedExportType(null);
        resetState();
        return;
      }
    } catch (err) {
      setError(getErrorMessage(err, t));
    } finally {
      setExporting(false);
    }
  };

  return (
    <>
      <AppButton
        variant="softPrimary"
        disabled={disabled || selectedYear === null}
        onClick={openModal}
        className={triggerClassName}
      >
        <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-4l-4 4m0 0l-4-4m4 4V4" />
        </svg>
        {t('degiro.reports.exportButton')}
      </AppButton>

      {open && (
        <div className="absolute inset-0 z-50 flex items-center justify-center overflow-y-auto rounded-[inherit] bg-dark-900/70 px-4 py-6 backdrop-blur-sm md:px-6" role="dialog" aria-modal="true" aria-labelledby="degiro-export-dialog-title">
          <div className="absolute inset-0 rounded-[inherit]" onClick={exporting ? undefined : closeModal} aria-hidden="true" />

          <div className="relative z-10 w-full max-w-2xl overflow-hidden rounded-[28px] border border-primary-500/20 bg-white/95 shadow-2xl shadow-black/30 dark:border-primary-500/15 dark:bg-dark-800/95">
            <div className="border-b border-light-300/80 bg-gradient-to-r from-primary-500/10 via-primary-400/5 to-transparent px-6 py-5 dark:border-dark-600 dark:from-primary-500/15 dark:via-primary-500/5">
              <div className="flex items-start justify-between gap-4">
                <div className="space-y-1">
                  <p className="text-xs font-black uppercase tracking-[0.22em] text-primary-700 dark:text-primary-400">
                    {t('degiro.reports.exportDialog.eyebrow')}
                  </p>
                  <h3 id="degiro-export-dialog-title" className="text-2xl font-black text-dark-900 dark:text-white">
                    {t('degiro.reports.exportDialog.title', { year: selectedYear ?? '' })}
                  </h3>
                </div>

                {!exporting && (
                  <button
                    type="button"
                    onClick={closeModal}
                    aria-label={t('degiro.reports.exportDialog.close')}
                    className="inline-flex h-10 w-10 items-center justify-center rounded-full border border-light-300 bg-white/70 text-dark-700 transition-colors hover:border-light-400 hover:bg-white dark:border-dark-600 dark:bg-dark-700/80 dark:text-gray-300 dark:hover:border-dark-500 dark:hover:bg-dark-700"
                  >
                    <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M6 18L18 6M6 6l12 12" />
                    </svg>
                  </button>
                )}
              </div>
            </div>

            <div className="space-y-5 px-6 py-6">
              {!showGoogleSuccessState && (
                <div className="space-y-3" role="radiogroup" aria-label={t('degiro.reports.exportDialog.methodLabel')}>
                  <p className="text-sm font-semibold text-light-700 dark:text-gray-400">{t('degiro.reports.exportDialog.methodLabel')}</p>

                  <div className="grid gap-3 md:grid-cols-2">
                    <button
                      type="button"
                      role="radio"
                      aria-checked={selectedExportType === 'google'}
                      disabled={exporting}
                      onClick={() => setSelectedExportType('google')}
                      className={[
                        'rounded-2xl border p-5 text-left transition-all disabled:cursor-not-allowed disabled:opacity-50',
                        selectedExportType === 'google'
                          ? 'border-primary-500/55 bg-primary-500/15 ring-2 ring-primary-500/30 dark:border-primary-500/45 dark:bg-primary-500/15'
                          : 'border-light-300 bg-light-100/80 hover:border-light-400 hover:bg-light-200/80 dark:border-dark-600 dark:bg-dark-700/60 dark:hover:border-dark-500 dark:hover:bg-dark-700/90',
                      ].join(' ')}
                    >
                      <div className="flex items-start justify-between gap-4">
                        <div className="space-y-2">
                          <div className="inline-flex h-11 w-11 items-center justify-center rounded-2xl bg-white/85 text-dark-900 shadow-sm shadow-black/5 dark:bg-dark-800/80 dark:text-gray-100">
                            <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 10h18M3 6h18M3 14h10m-4 4h4" />
                            </svg>
                          </div>
                          <div>
                            <p className="text-base font-black text-dark-900 dark:text-white">{t('degiro.reports.types.google')}</p>
                            <p className="mt-1 text-sm text-light-700 dark:text-gray-400">{t('degiro.reports.types.googleDescription')}</p>
                          </div>
                        </div>

                        <span
                          className={[
                            'mt-0.5 inline-flex h-5 w-5 shrink-0 items-center justify-center rounded-full border-2 transition-colors',
                            selectedExportType === 'google'
                              ? 'border-primary-600 bg-primary-600 text-white dark:border-primary-400 dark:bg-primary-400 dark:text-dark-900'
                              : 'border-dark-900/25 bg-white/75 text-transparent dark:border-gray-200/25 dark:bg-dark-700/60',
                          ].join(' ')}
                        >
                          <span className="h-2 w-2 rounded-full bg-current" />
                        </span>
                      </div>
                    </button>

                    <button
                      type="button"
                      role="radio"
                      aria-checked={selectedExportType === 'excel'}
                      disabled={exporting}
                      onClick={() => setSelectedExportType('excel')}
                      className={[
                        'rounded-2xl border p-5 text-left transition-all disabled:cursor-not-allowed disabled:opacity-50',
                        selectedExportType === 'excel'
                          ? 'border-primary-500/55 bg-primary-500/15 ring-2 ring-primary-500/30 dark:border-primary-500/45 dark:bg-primary-500/15'
                          : 'border-light-300 bg-light-100/80 hover:border-light-400 hover:bg-light-200/80 dark:border-dark-600 dark:bg-dark-700/60 dark:hover:border-dark-500 dark:hover:bg-dark-700/90',
                      ].join(' ')}
                    >
                      <div className="flex items-start justify-between gap-4">
                        <div className="space-y-2">
                          <div className="inline-flex h-11 w-11 items-center justify-center rounded-2xl bg-white/85 text-dark-900 shadow-sm shadow-black/5 dark:bg-dark-800/80 dark:text-gray-100">
                            <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-4l-4 4m0 0l-4-4m4 4V4" />
                            </svg>
                          </div>
                          <div>
                            <p className="text-base font-black text-dark-900 dark:text-white">{t('degiro.reports.types.excel')}</p>
                            <p className="mt-1 text-sm text-light-700 dark:text-gray-400">{t('degiro.reports.types.excelDescription')}</p>
                          </div>
                        </div>

                        <span
                          className={[
                            'mt-0.5 inline-flex h-5 w-5 shrink-0 items-center justify-center rounded-full border-2 transition-colors',
                            selectedExportType === 'excel'
                              ? 'border-primary-600 bg-primary-600 text-white dark:border-primary-400 dark:bg-primary-400 dark:text-dark-900'
                              : 'border-dark-900/25 bg-white/75 text-transparent dark:border-gray-200/25 dark:bg-dark-700/60',
                          ].join(' ')}
                        >
                          <span className="h-2 w-2 rounded-full bg-current" />
                        </span>
                      </div>
                    </button>
                  </div>
                </div>
              )}

              {exporting && (
                <div className="rounded-2xl border border-primary-500/25 bg-primary-500/8 px-4 py-3 text-sm font-semibold text-dark-900 dark:text-gray-100">
                  {t('degiro.reports.processingNotice')}
                </div>
              )}

              {successMessage && (
                <div className="space-y-3">
                  <div className="rounded-2xl border border-green-400/50 bg-green-100/60 px-4 py-3 text-sm font-semibold text-green-700 dark:border-green-500/50 dark:bg-green-500/10 dark:text-green-300">
                    {successMessage}
                  </div>
                </div>
              )}

              {error && (
                <div className="rounded-2xl border border-red-400/50 bg-red-100/60 px-4 py-3 text-sm font-semibold text-red-700 dark:border-red-500/50 dark:bg-red-500/10 dark:text-red-300">
                  {error}
                </div>
              )}

              <div className="flex justify-end gap-3 pt-4">
                {showGoogleSuccessState ? (
                  <>
                    <AppButton variant="secondary" onClick={closeModal}>
                      {t('degiro.reports.exportDialog.close')}
                    </AppButton>
                    <a
                      href={googleResult?.spreadsheetUrl}
                      target="_blank"
                      rel="noreferrer"
                      className="inline-flex items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-primary-500 to-primary-400 px-5 py-3 font-black text-black shadow-lg shadow-primary-500/20 transition-all hover:from-primary-400 hover:to-primary-500"
                    >
                      {t('degiro.reports.openGoogleSheet')}
                    </a>
                  </>
                ) : (
                  <AppButton variant="primary" onClick={handleExport} disabled={exporting || selectedExportType === null} isLoading={exporting}>
                    {t('degiro.reports.exportDialog.start')}
                  </AppButton>
                )}
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  );
}