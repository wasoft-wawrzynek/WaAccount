import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getInvoiceStatus, processInvoice } from '../../api/index';
import type { InvoiceStatusResponse, ProcessInvoiceResponse, ApiError } from '../../api/index';
import { AppSelect } from '../../components/ui/AppSelect';
import { buildPeriodOptions, parsePeriod } from './preview/helpers';
import { InvoiceStatusCards } from './preview/InvoiceStatusCards';
import { InvoicePreview } from './preview/InvoicePreview';
import { ProcessInvoiceModal } from './preview/ProcessInvoiceModal';
import { HolidayFundCard } from './preview/HolidayFundCard';

export function Module() {
  const { t, i18n } = useTranslation();
  const [selectedPeriod, setSelectedPeriod] = useState<string>('');
  const [loading, setLoading] = useState<boolean>(false);
  const [processing, setProcessing] = useState<boolean>(false);
  const [showModal, setShowModal] = useState<boolean>(false);
  const [status, setStatus] = useState<InvoiceStatusResponse | null>(null);
  const [result, setResult] = useState<ProcessInvoiceResponse | null>(null);
  const [error, setError] = useState<string>('');

  const periodOptions = useMemo(() => buildPeriodOptions(i18n.language === 'pl' ? 'pl-PL' : 'en-US'), [i18n.language]);

  useEffect(() => {
    if (!selectedPeriod) {
      setStatus(null);
      return;
    }

    const { year, month } = parsePeriod(selectedPeriod);
    let cancelled = false;
    setLoading(true);
    setError('');
    setResult(null);
    setStatus(null);

    getInvoiceStatus(year, month)
      .then((data) => { if (!cancelled) setStatus(data); })
      .catch((err) => { if (!cancelled) setError((err as ApiError).message || t('common.error')); })
      .finally(() => { if (!cancelled) setLoading(false); });

    return () => { cancelled = true; };
  }, [selectedPeriod, t]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedPeriod) return;
    setShowModal(true);
  };

  const handleModalConfirm = async (invoiceDate: string, saleDate: string) => {
    setShowModal(false);
    const { year, month } = parsePeriod(selectedPeriod);
    setProcessing(true);
    setError('');
    setResult(null);

    try {
      const processResult = await processInvoice({ month, year, invoiceDate, saleDate });
      setResult(processResult);

      try {
        const refreshedStatus = await getInvoiceStatus(year, month);
        setStatus(refreshedStatus);
      } catch (statusRefreshError) {
        console.error('Failed to refresh invoice status after processing', statusRefreshError);
      }
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setProcessing(false);
    }
  };

  return (
    <div className="space-y-8">
      {showModal && selectedPeriod && (() => {
        const { year, month } = parsePeriod(selectedPeriod);
        return (
          <ProcessInvoiceModal
            year={year}
            month={month}
            onConfirm={handleModalConfirm}
            onCancel={() => setShowModal(false)}
          />
        );
      })()}
      <form onSubmit={handleSubmit} className="space-y-8">
        <div className="flex flex-col sm:flex-row sm:items-end gap-4">
          <div className="flex-1 space-y-2">
            <label htmlFor="period" className="block text-sm font-bold text-dark-900 dark:text-primary-500 uppercase tracking-wide">
              {t('invoices.form.periodLabel')}
            </label>
            <AppSelect
              id="period"
              value={selectedPeriod}
              options={periodOptions}
              placeholder={t('invoices.form.periodPlaceholder')}
              onChange={(val) => {
                setStatus(null);
                setResult(null);
                setError('');
                setSelectedPeriod(val);
              }}
              size="lg"
              required
            />
          </div>
          <SubmitButton processing={processing} disabled={!selectedPeriod || loading} />
        </div>

        {loading && <StatusLoading />}

        {selectedPeriod && !loading && (() => {
          const { year, month } = parsePeriod(selectedPeriod);
          if (status && (status.year !== year || status.month !== month)) return null;
          
          return (
          <div className="space-y-4 animate-in fade-in slide-in-from-top-4 duration-500">
            {status && (
              <>
                <InvoiceStatusCards status={status} />
                {status.invoice && <InvoicePreview invoice={status.invoice} />}
              </>
            )}
            <HolidayFundCard year={year} month={month} />
          </div>
          );
        })()}
      </form>

      {error && <ErrorBanner message={error} />}
      {result && <ResultPanel result={result} status={status} />}
    </div>
  );
}

function StatusLoading() {
  const { t } = useTranslation();
  return (
    <div className="flex items-center gap-3 p-6 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-2xl">
      <svg className="animate-spin h-5 w-5 text-primary-500" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
        <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
        <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
      </svg>
      <span className="text-dark-700 dark:text-gray-300 font-medium">{t('invoices.status.loading')}</span>
    </div>
  );
}

function SubmitButton({ processing, disabled }: { processing: boolean; disabled: boolean }) {
  const { t } = useTranslation();
  return (
    <button
      type="submit"
      disabled={processing || disabled}
      className="w-full sm:w-auto relative group overflow-hidden bg-primary-500 hover:bg-primary-400 text-black font-bold py-2.5 px-6 border-2 border-primary-500 hover:border-primary-400 rounded-xl shadow-md shadow-primary-500/20 hover:shadow-primary-500/40 transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center gap-2 whitespace-nowrap text-lg"
    >
      {processing ? (
        <>
          <svg className="animate-spin h-4 w-4" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
            <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
            <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
          </svg>
          {t('common.processing')}
        </>
      ) : (
        <>
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M13 10V3L4 14h7v7l9-11h-7z" />
          </svg>
          {t('invoices.form.processButton')}
        </>
      )}
    </button>
  );
}

function ErrorBanner({ message }: { message: string }) {
  return (
    <div className="mt-8 p-6 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 backdrop-blur-sm rounded-2xl animate-in fade-in slide-in-from-top-4 duration-500">
      <div className="flex items-start gap-4">
        <svg className="w-6 h-6 text-red-600 dark:text-red-400 flex-shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
        </svg>
        <p className="text-red-700 dark:text-red-300 font-semibold">{message}</p>
      </div>
    </div>
  );
}

type ProcessResultKind = 'success' | 'alreadyProcessed' | 'reminderSent' | 'unknown';

function ResultPanel({ result, status }: { result: ProcessInvoiceResponse; status: InvoiceStatusResponse | null }) {
  const { t } = useTranslation();

  const resultKind = resolveResultKind(result);
  const invoiceUrl = result.driveFileUrl ?? status?.driveFileUrl;
  const timeLogUrl = status?.timeLogSheetUrl;

  const style = resultKind === 'success'
    ? {
      container: 'bg-green-100/50 dark:bg-green-500/10 border-green-400/50 dark:border-green-500/40',
      icon: 'text-green-600 dark:text-green-400',
      text: 'text-green-900 dark:text-green-200',
      subtext: 'text-green-800/90 dark:text-green-300/90',
    }
    : resultKind === 'reminderSent'
      ? {
        container: 'bg-amber-100/50 dark:bg-amber-500/10 border-amber-400/50 dark:border-amber-500/40',
        icon: 'text-amber-600 dark:text-amber-400',
        text: 'text-amber-900 dark:text-amber-200',
        subtext: 'text-amber-800/90 dark:text-amber-300/90',
      }
      : {
        container: 'bg-light-100/60 dark:bg-black/40 border-light-300 dark:border-dark-600',
        icon: 'text-primary-600 dark:text-primary-400',
        text: 'text-dark-900 dark:text-white',
        subtext: 'text-dark-700 dark:text-gray-300',
      };

  const title = resultKind === 'success'
    ? t('invoices.result.successTitle')
    : resultKind === 'alreadyProcessed'
      ? t('invoices.result.alreadyProcessedTitle')
      : resultKind === 'reminderSent'
        ? t('invoices.result.reminderSentTitle')
        : t('invoices.result.unknownTitle');

  const description = resultKind === 'success'
    ? t('invoices.result.successDescription')
    : resultKind === 'alreadyProcessed'
      ? t('invoices.result.alreadyProcessedDescription')
      : resultKind === 'reminderSent'
        ? t('invoices.result.reminderSentDescription')
        : (result.message || t('invoices.result.unknownDescription'));

  return (
    <div className="mt-8 space-y-4 animate-in fade-in slide-in-from-bottom-4 duration-500">
      <div className="flex items-center gap-3">
        <div className="p-2 bg-primary-600/20 dark:bg-primary-500/20 rounded-lg">
          <svg className="w-6 h-6 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
          </svg>
        </div>
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{t('invoices.result.title')}</h2>
      </div>

      <div className={`border-2 rounded-2xl p-6 space-y-4 ${style.container}`}>
        <div className="flex items-start gap-3">
          <div className="mt-0.5">
            <svg className={`w-6 h-6 ${style.icon}`} fill="none" viewBox="0 0 24 24" stroke="currentColor">
              {resultKind === 'success'
                ? <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
                : resultKind === 'reminderSent'
                  ? <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M8 10h.01M12 10h.01M16 10h.01M9 16H5a2 2 0 01-2-2V6a2 2 0 012-2h14a2 2 0 012 2v8a2 2 0 01-2 2h-4l-3 3-3-3z" />
                  : <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
              }
            </svg>
          </div>
          <div className="space-y-1">
            <p className={`text-lg font-black ${style.text}`}>{title}</p>
            <p className={`text-sm ${style.subtext}`}>{description}</p>
            {resultKind === 'reminderSent' && result.recipientEmail && (
              <p className={`text-sm font-semibold ${style.subtext}`}>
                {t('invoices.result.recipient')}: {result.recipientEmail}
              </p>
            )}
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          {(resultKind === 'success' || resultKind === 'alreadyProcessed') && invoiceUrl && (
            <a
              href={invoiceUrl}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-2 rounded-xl bg-primary-500 hover:bg-primary-400 text-black font-bold px-4 py-2 border-2 border-primary-500 hover:border-primary-400 transition-colors"
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M14 3h7m0 0v7m0-7L10 14" />
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M5 5h5m-5 0v14h14v-5" />
              </svg>
              {t('invoices.result.openInvoice')}
            </a>
          )}

          {resultKind === 'reminderSent' && timeLogUrl && (
            <a
              href={timeLogUrl}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-2 rounded-xl border-2 border-amber-600/50 dark:border-amber-400/50 text-amber-900 dark:text-amber-200 font-bold px-4 py-2 hover:bg-amber-100/70 dark:hover:bg-amber-500/15 transition-colors"
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M14 3h7m0 0v7m0-7L10 14" />
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M5 5h5m-5 0v14h14v-5" />
              </svg>
              {t('invoices.result.openTimeLog')}
            </a>
          )}
        </div>
      </div>
    </div>
  );
}

function resolveResultKind(result: ProcessInvoiceResponse): ProcessResultKind {
  const normalizedType = result.resultType?.toLowerCase();

  if (normalizedType === 'success') {
    return 'success';
  }

  if (normalizedType === 'already_processed') {
    return 'alreadyProcessed';
  }

  if (normalizedType === 'reminder_sent') {
    return 'reminderSent';
  }

  if (result.driveFileUrl) {
    return 'success';
  }

  if (result.recipientEmail) {
    return 'reminderSent';
  }

  if (result.message?.toLowerCase().includes('already')) {
    return 'alreadyProcessed';
  }

  return 'unknown';
}
