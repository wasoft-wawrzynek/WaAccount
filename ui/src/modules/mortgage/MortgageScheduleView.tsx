import { useCallback, useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgageSchedule } from '../../api/mortgage/endpoints';
import type { MortgageScheduleDto, ScheduleEntryDto } from '../../api/mortgage/models';
import type { ApiError } from '../../api';

interface Props {
  mortgageId: number;
  onBack: () => void;
  onAddRateChange: () => void;
  onAddOverpayment: () => void;
  onRecordTrancheDisbursement: () => void;
  onScheduleLoaded?: (schedule: MortgageScheduleDto) => void;
}

const formatCurrency = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' }).format(value);

const formatPercent = (value: number): string =>
  `${(value * 100).toFixed(3)}%`;

const formatDate = (dateStr: string): string => {
  const date = new Date(dateStr);
  return date.toLocaleDateString('pl-PL', { year: 'numeric', month: '2-digit', day: '2-digit' });
};

export function MortgageScheduleView({ mortgageId, onBack, onAddRateChange, onAddOverpayment, onRecordTrancheDisbursement, onScheduleLoaded }: Props) {
  const { t } = useTranslation();
  const [schedule, setSchedule] = useState<MortgageScheduleDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const tRef = useRef(t);
  tRef.current = t;
  const onScheduleLoadedRef = useRef(onScheduleLoaded);
  onScheduleLoadedRef.current = onScheduleLoaded;

  const loadSchedule = useCallback(async () => {
    try {
      setLoading(true);
      const data = await getMortgageSchedule(mortgageId);
      setSchedule(data);
      onScheduleLoadedRef.current?.(data);
    } catch (err) {
      setError((err as ApiError).message || tRef.current('common.error'));
    } finally {
      setLoading(false);
    }
  }, [mortgageId]);

  useEffect(() => {
    loadSchedule();
  }, [loadSchedule]);

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <svg className="animate-spin h-8 w-8 text-primary-500" fill="none" viewBox="0 0 24 24">
          <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
          <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
        </svg>
      </div>
    );
  }

  if (error) {
    return (
      <div className="p-6 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-2xl">
        <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
      </div>
    );
  }

  if (!schedule) {
    return null;
  }

  const pendingTranches = schedule.tranches.filter((tr) => tr.disbursementDate === null);

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4 flex-wrap">
        <button
          type="button"
          onClick={onBack}
          className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all duration-300"
        >
          <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
        </button>
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{schedule.name}</h2>
        <div className="flex-1" />
        {schedule.tranches.length > 0 && (
          <button
            type="button"
            onClick={onRecordTrancheDisbursement}
            className="flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all duration-300 text-dark-700 dark:text-gray-300"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4" />
            </svg>
            {t('mortgage.schedule.recordTrancheDisbursement')}
            {pendingTranches.length > 0 && (
              <span className="inline-flex items-center justify-center w-5 h-5 text-xs font-black rounded-full bg-amber-400 text-black">
                {pendingTranches.length}
              </span>
            )}
          </button>
        )}
        <button
          type="button"
          onClick={onAddRateChange}
          className="flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all duration-300 text-dark-700 dark:text-gray-300"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
          </svg>
          {t('mortgage.schedule.addRateChange')}
        </button>
        <button
          type="button"
          onClick={onAddOverpayment}
          className="flex items-center gap-2 px-3 py-2 text-sm font-bold bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 rounded-xl transition-all duration-300 text-dark-700 dark:text-gray-300"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 6v6m0 0v6m0-6h6m-6 0H6" />
          </svg>
          {t('mortgage.schedule.addOverpayment')}
        </button>
      </div>

      {pendingTranches.length > 0 && (
        <div className="p-4 bg-amber-50/60 dark:bg-amber-900/10 border border-amber-300/50 dark:border-amber-700/50 rounded-xl flex items-center gap-3">
          <svg className="w-5 h-5 text-amber-500 dark:text-amber-400 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
          </svg>
          <p className="text-sm text-amber-700 dark:text-amber-300">
            {t('mortgage.schedule.pendingTranchesWarning', { count: pendingTranches.length })}
          </p>
          <button
            type="button"
            onClick={onRecordTrancheDisbursement}
            className="ml-auto text-sm font-bold text-amber-700 dark:text-amber-300 hover:text-amber-800 dark:hover:text-amber-200 underline underline-offset-2 transition-colors whitespace-nowrap"
          >
            {t('mortgage.schedule.recordNow')}
          </button>
        </div>
      )}

      <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
        {[
          { label: t('mortgage.schedule.totalLoan'), value: formatCurrency(schedule.totalLoanAmount) },
          { label: t('mortgage.schedule.outstandingPrincipal'), value: formatCurrency(schedule.outstandingPrincipal) },
          { label: t('mortgage.schedule.totalPaid'), value: formatCurrency(schedule.totalPaid) },
          { label: t('mortgage.schedule.totalRemaining'), value: formatCurrency(schedule.totalRemaining) },
        ].map((stat) => (
          <div key={stat.label} className="p-4 bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border border-primary-600/20 dark:border-primary-500/20 rounded-xl">
            <p className="text-xs font-bold text-light-600 dark:text-gray-400 uppercase tracking-wide mb-1">{stat.label}</p>
            <p className="text-lg font-black text-dark-900 dark:text-primary-400">{stat.value}</p>
          </div>
        ))}
      </div>

      {schedule.entries.length === 0 ? (
        <div className="p-8 bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl text-center">
          <svg className="w-12 h-12 mx-auto mb-3 text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2" />
          </svg>
          <p className="text-dark-500 dark:text-gray-400 font-semibold">{t('mortgage.schedule.noEntriesYet')}</p>
          <p className="text-sm text-light-500 dark:text-gray-500 mt-1">{t('mortgage.schedule.noEntriesHint')}</p>
        </div>
      ) : (
        <div className="bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl overflow-hidden">
          <div className="overflow-x-auto max-h-[60vh] overflow-y-auto">
            <table className="w-full text-sm">
              <thead className="sticky top-0 bg-primary-600/10 dark:bg-primary-500/10 backdrop-blur-sm">
                <tr>
                  <th className="px-4 py-3 text-left font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">#</th>
                  <th className="px-4 py-3 text-left font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.schedule.paymentDate')}</th>
                  <th className="px-4 py-3 text-right font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.schedule.outstanding')}</th>
                  <th className="px-4 py-3 text-right font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.schedule.installment')}</th>
                  <th className="px-4 py-3 text-right font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.schedule.interest')}</th>
                  <th className="px-4 py-3 text-right font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.schedule.principal')}</th>
                  <th className="px-4 py-3 text-right font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">{t('mortgage.schedule.rate')}</th>
                  <th className="px-4 py-3 text-left font-bold text-dark-700 dark:text-gray-300 whitespace-nowrap">
                    <span className="sr-only">{t('mortgage.schedule.gracePeriod')}</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {schedule.entries.map((entry: ScheduleEntryDto, index: number) => (
                  <tr
                    key={entry.installmentNumber}
                    className={`border-t border-primary-600/10 dark:border-primary-500/10 ${
                      entry.isGracePeriod
                        ? 'bg-amber-50/60 dark:bg-amber-900/10'
                        : entry.trancheAmount > 0
                          ? 'bg-blue-50/60 dark:bg-blue-900/10'
                          : index % 2 === 0 ? '' : 'bg-light-100/30 dark:bg-dark-900/30'
                    }`}
                  >
                    <td className="px-4 py-2.5 text-dark-500 dark:text-gray-500 font-medium">{entry.installmentNumber}</td>
                    <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300 whitespace-nowrap">{formatDate(entry.paymentDate)}</td>
                    <td className="px-4 py-2.5 text-right text-dark-700 dark:text-gray-300 whitespace-nowrap font-medium">{formatCurrency(entry.outstandingPrincipal)}</td>
                    <td className="px-4 py-2.5 text-right text-dark-900 dark:text-white whitespace-nowrap font-bold">{formatCurrency(entry.installmentAmount)}</td>
                    <td className="px-4 py-2.5 text-right text-red-600 dark:text-red-400 whitespace-nowrap">{formatCurrency(entry.interestAmount)}</td>
                    <td className="px-4 py-2.5 text-right text-green-600 dark:text-green-400 whitespace-nowrap">{formatCurrency(entry.principalAmount)}</td>
                    <td className="px-4 py-2.5 text-right text-dark-500 dark:text-gray-500 whitespace-nowrap text-xs">{formatPercent(entry.totalRate)}</td>
                    <td className="px-4 py-2.5 whitespace-nowrap flex flex-col gap-0.5">
                      {entry.isGracePeriod && (
                        <span className="inline-flex items-center px-2 py-0.5 rounded-md text-xs font-bold bg-amber-100 dark:bg-amber-900/40 text-amber-700 dark:text-amber-400 border border-amber-300/50 dark:border-amber-700/50">
                          {t('mortgage.schedule.gracePeriod')}
                        </span>
                      )}
                      {entry.trancheAmount > 0 && (
                        <span className="inline-flex items-center px-2 py-0.5 rounded-md text-xs font-bold bg-blue-100 dark:bg-blue-900/40 text-blue-700 dark:text-blue-400 border border-blue-300/50 dark:border-blue-700/50">
                          +{formatCurrency(entry.trancheAmount)}
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
