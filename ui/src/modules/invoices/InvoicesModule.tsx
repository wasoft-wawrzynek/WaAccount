import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getInvoiceStatus, processInvoice } from '../../api/index';
import type { InvoiceStatusResponse, ProcessInvoiceResponse, ApiError } from '../../api/index';
import { buildPeriodOptions, parsePeriod } from './helpers';
import { InvoiceStatusCards } from './InvoiceStatusCards';
import { InvoicePreview } from './InvoicePreview';

export function InvoicesModule() {
  const { t, i18n } = useTranslation();
  const [selectedPeriod, setSelectedPeriod] = useState<string>('');
  const [loading, setLoading] = useState<boolean>(false);
  const [processing, setProcessing] = useState<boolean>(false);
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

    const { year, month } = parsePeriod(selectedPeriod);
    setProcessing(true);
    setError('');
    setResult(null);

    try {
      setResult(await processInvoice({ month, year }));
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setProcessing(false);
    }
  };

  return (
    <div className="p-8 sm:p-12">
      <form onSubmit={handleSubmit} className="space-y-8">
        <PeriodSelect value={selectedPeriod} options={periodOptions} onChange={setSelectedPeriod} />

        {loading && <StatusLoading />}

        {status && !loading && (
          <div className="space-y-4 animate-in fade-in slide-in-from-top-4 duration-500">
            <InvoiceStatusCards status={status} />
            {status.invoice && <InvoicePreview invoice={status.invoice} />}
          </div>
        )}

        <SubmitButton processing={processing} disabled={!selectedPeriod} />
      </form>

      {error && <ErrorBanner message={error} />}
      {result && <ResultPanel result={result} />}
    </div>
  );
}

function PeriodSelect({ value, options, onChange }: { value: string; options: { value: string; label: string }[]; onChange: (v: string) => void }) {
  const { t } = useTranslation();
  return (
    <div className="space-y-2">
      <label htmlFor="period" className="block text-sm font-bold text-dark-900 dark:text-primary-500 uppercase tracking-wide">
        {t('invoices.form.periodLabel')}
      </label>
      <select
        id="period"
        value={value}
        onChange={(e) => onChange(e.target.value)}
        required
        className="w-full px-6 py-4 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-xl focus:ring-4 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white transition-all duration-300 font-medium text-lg hover:border-light-400 dark:hover:border-dark-500 appearance-none cursor-pointer"
      >
        <option value="">{t('invoices.form.periodPlaceholder')}</option>
        {options.map((opt) => (
          <option key={opt.value} value={opt.value}>{opt.label}</option>
        ))}
      </select>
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
      className="w-full relative group overflow-hidden bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-black py-5 px-8 rounded-xl shadow-2xl shadow-primary-500/30 hover:shadow-primary-500/50 transform hover:scale-[1.02] active:scale-[0.98] transition-all duration-300 disabled:opacity-50 disabled:cursor-not-allowed disabled:transform-none flex items-center justify-center gap-3 text-lg"
    >
      <span className="absolute inset-0 bg-gradient-to-r from-transparent via-white/20 to-transparent translate-x-[-200%] group-hover:translate-x-[200%] transition-transform duration-1000"></span>
      {processing ? (
        <>
          <svg className="animate-spin h-6 w-6" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
            <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
            <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
          </svg>
          <span className="relative">{t('common.processing')}</span>
        </>
      ) : (
        <>
          <svg className="w-6 h-6 relative group-hover:rotate-12 transition-transform" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M13 10V3L4 14h7v7l9-11h-7z" />
          </svg>
          <span className="relative">{t('invoices.form.processButton')}</span>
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

function ResultPanel({ result }: { result: ProcessInvoiceResponse }) {
  const { t } = useTranslation();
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
      <div className="bg-light-100/50 dark:bg-black/60 border-2 border-primary-600/30 dark:border-primary-500/30 backdrop-blur-sm rounded-2xl p-6 overflow-x-auto">
        <pre className="text-sm text-dark-700 dark:text-primary-300/90 font-mono leading-relaxed">
          {JSON.stringify(result, null, 2)}
        </pre>
      </div>
    </div>
  );
}
