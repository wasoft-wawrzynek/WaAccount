import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { setInterestRates } from '../../api/mortgage/endpoints';
import type { MortgageSchedule } from '../../api/mortgage/models';
import type { ApiError } from '../../api';

interface Props {
  mortgageId: number;
  schedule: MortgageSchedule | null;
  onBack: () => void;
  onSuccess: () => void;
}

const formatPercent = (value: number): string => `${(value * 100).toFixed(3)}%`;

const formatDate = (dateStr: string): string => {
  const date = new Date(dateStr);
  return date.toLocaleDateString('pl-PL', { year: 'numeric', month: '2-digit', day: '2-digit' });
};

export function AddRateChangeView({ mortgageId, schedule, onBack, onSuccess }: Props) {
  const { t } = useTranslation();
  const [newWiborRate, setNewWiborRate] = useState('');
  const [firstRateDate, setFirstRateDate] = useState('');
  const [loading, setLoading] = useState(false);
  const [removing, setRemoving] = useState(false);
  const [error, setError] = useState('');

  const existingRates = schedule?.interestRateChanges
    .slice()
    .sort((a, b) => new Date(a.effectiveDate).getTime() - new Date(b.effectiveDate).getTime())
    .map((change) => change.newWiborRate) ?? [];

  const existingFirstRateDate = schedule?.interestRateChanges
    .slice()
    .sort((a, b) => new Date(a.effectiveDate).getTime() - new Date(b.effectiveDate).getTime())[0]
    ?.effectiveDate;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    try {
      const nextRate = parseFloat(newWiborRate) / 100;
      const rates = [...existingRates, nextRate];

      if (!existingFirstRateDate && !firstRateDate) {
        setError(t('mortgage.rateChange.firstRateDateRequired'));
        return;
      }

      await setInterestRates(mortgageId, {
        firstRateDate: existingFirstRateDate ?? new Date(firstRateDate).toISOString(),
        rates
      });
      setNewWiborRate('');
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  };

  const handleRemoveLast = async () => {
    if (!window.confirm(t('mortgage.rateChange.removeLastConfirm')))
    {
      return;
    }

    setRemoving(true);
    setError('');
    try
    {
      await setInterestRates(mortgageId, {
        firstRateDate: existingFirstRateDate,
        rates: existingRates.slice(0, -1)
      });
      onSuccess();
    }
    catch (err)
    {
      setError((err as ApiError).message || t('common.error'));
    }
    finally
    {
      setRemoving(false);
    }
  };

  const inputClass = "w-full px-4 py-3 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-xl focus:ring-4 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white placeholder-light-500 dark:placeholder-gray-500 transition-all duration-300 font-medium";
  const labelClass = "block text-sm font-bold text-dark-900 dark:text-primary-500 uppercase tracking-wide mb-2";

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button
          type="button"
          onClick={onBack}
          className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all"
        >
          <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
        </button>
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('mortgage.rateChange.title')}
        </h2>
      </div>

      <div className="p-4 bg-blue-50/60 dark:bg-blue-900/10 border border-blue-300/50 dark:border-blue-700/50 rounded-xl flex gap-3">
        <svg className="w-5 h-5 text-blue-500 dark:text-blue-400 flex-shrink-0 mt-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 16h-1v-4h-1m1-4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
        </svg>
        <p className="text-sm text-blue-700 dark:text-blue-300">
          {t('mortgage.rateChange.autoDateInfo')}
        </p>
      </div>

      {schedule && schedule.interestRateChanges.length > 0 && (
        <div className="bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl overflow-hidden">
          <div className="px-4 py-3 bg-primary-600/10 dark:bg-primary-500/10">
            <div className="flex items-center justify-between gap-3">
              <h3 className="text-sm font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
                {t('mortgage.rateChange.historyTitle')}
              </h3>
              <button
                type="button"
                onClick={handleRemoveLast}
                disabled={loading || removing}
                className="px-3 py-1.5 rounded-lg border border-red-500/40 text-red-700 dark:text-red-300 hover:border-red-500/70 disabled:opacity-50 text-xs font-bold uppercase tracking-wide transition-all"
              >
                {t('mortgage.rateChange.removeLastButton')}
              </button>
            </div>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-primary-600/10 dark:border-primary-500/10">
                  <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('mortgage.rateChange.history.effectiveDate')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.rateChange.history.wiborRate')}</th>
                </tr>
              </thead>
              <tbody>
                {schedule.interestRateChanges.map((change) => (
                  <tr key={change.id} className="border-t border-primary-600/10 dark:border-primary-500/10">
                    <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{formatDate(change.effectiveDate)}</td>
                    <td className="px-4 py-2.5 text-right font-semibold text-dark-900 dark:text-white">{formatPercent(change.newWiborRate)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      <form onSubmit={handleSubmit} className="space-y-6">
        {!existingFirstRateDate && (
          <div>
            <label className={labelClass}>{t('mortgage.rateChange.firstRateDateLabel')}</label>
            <input
              type="date"
              value={firstRateDate}
              onChange={(e) => setFirstRateDate(e.target.value)}
              required
              className={inputClass}
            />
          </div>
        )}

        <div>
          <label className={labelClass}>{t('mortgage.rateChange.newWiborRateLabel')}</label>
          <div className="relative">
            <input
              type="number"
              step="0.001"
              min="0"
              max="100"
              value={newWiborRate}
              onChange={(e) => setNewWiborRate(e.target.value)}
              placeholder="e.g. 5.82"
              required
              className={inputClass + " pr-8"}
            />
            <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">%</span>
          </div>
        </div>

        {error && (
          <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl">
            <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
          </div>
        )}

        <button
          type="submit"
          disabled={loading || removing}
          className="w-full bg-gradient-to-r from-primary-500 to-primary-400 text-black font-black py-4 rounded-xl shadow-lg hover:from-primary-400 hover:to-primary-500 transition-all disabled:opacity-50 flex items-center justify-center gap-2"
        >
          {loading ? (
            <>
              <svg className="animate-spin h-5 w-5" fill="none" viewBox="0 0 24 24">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
              </svg>
              <span>{t('common.processing')}</span>
            </>
          ) : (
            <span>{t('mortgage.rateChange.submitButton')}</span>
          )}
        </button>
      </form>
    </div>
  );
}

