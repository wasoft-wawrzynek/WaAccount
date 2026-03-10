import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { addOverpayment } from '../../api/mortgage/endpoints';
import type { MortgageScheduleDto } from '../../api/mortgage/models';
import type { ApiError } from '../../api';

interface Props {
  mortgageId: number;
  schedule: MortgageScheduleDto | null;
  onBack: () => void;
  onSuccess: () => void;
}

const formatCurrency = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' }).format(value);

const formatDate = (dateStr: string): string => {
  const date = new Date(dateStr);
  return date.toLocaleDateString('pl-PL', { year: 'numeric', month: '2-digit', day: '2-digit' });
};

export function AddOverpaymentView({ mortgageId, schedule, onBack, onSuccess }: Props) {
  const { t } = useTranslation();
  const [amount, setAmount] = useState('');
  const [paymentDate, setPaymentDate] = useState('');
  const [targetInstallmentAmount, setTargetInstallmentAmount] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    try {
      await addOverpayment(mortgageId, {
        amount: parseFloat(amount),
        paymentDate: new Date(paymentDate).toISOString(),
        targetInstallmentAmount: targetInstallmentAmount ? parseFloat(targetInstallmentAmount) : undefined
      });
      onSuccess();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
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
          {t('mortgage.overpayment.title')}
        </h2>
      </div>

      {schedule && schedule.overpayments.length > 0 && (
        <div className="bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl overflow-hidden">
          <div className="px-4 py-3 bg-primary-600/10 dark:bg-primary-500/10">
            <h3 className="text-sm font-bold text-dark-700 dark:text-gray-300 uppercase tracking-wide">
              {t('mortgage.overpayment.historyTitle')}
            </h3>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-primary-600/10 dark:border-primary-500/10">
                  <th className="px-4 py-2.5 text-left font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.paymentDate')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.amount')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.interest')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.principalReduction')}</th>
                  <th className="px-4 py-2.5 text-right font-bold text-dark-700 dark:text-gray-300">{t('mortgage.overpayment.history.targetInstallment')}</th>
                </tr>
              </thead>
              <tbody>
                {schedule.overpayments.map((op) => (
                  <tr key={op.id} className="border-t border-primary-600/10 dark:border-primary-500/10">
                    <td className="px-4 py-2.5 text-dark-700 dark:text-gray-300">{formatDate(op.paymentDate)}</td>
                    <td className="px-4 py-2.5 text-right font-semibold text-dark-900 dark:text-white">{formatCurrency(op.amount)}</td>
                    <td className="px-4 py-2.5 text-right text-red-600 dark:text-red-400">{formatCurrency(op.accruedInterest)}</td>
                    <td className="px-4 py-2.5 text-right text-green-600 dark:text-green-400">{formatCurrency(op.principalReduction)}</td>
                    <td className="px-4 py-2.5 text-right text-dark-700 dark:text-gray-300">
                      {op.targetInstallmentAmount != null ? formatCurrency(op.targetInstallmentAmount) : '—'}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      <form onSubmit={handleSubmit} className="space-y-6">
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-6">
          <div>
            <label className={labelClass}>{t('mortgage.overpayment.amountLabel')}</label>
            <input
              type="number"
              step="0.01"
              min="1"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="10000"
              required
              className={inputClass}
            />
          </div>
          <div>
            <label className={labelClass}>{t('mortgage.overpayment.paymentDateLabel')}</label>
            <input
              type="date"
              value={paymentDate}
              onChange={(e) => setPaymentDate(e.target.value)}
              required
              className={inputClass}
            />
          </div>
          <div className="sm:col-span-2">
            <label className={labelClass}>{t('mortgage.overpayment.targetInstallmentLabel')}</label>
            <input
              type="number"
              step="0.01"
              min="0"
              value={targetInstallmentAmount}
              onChange={(e) => setTargetInstallmentAmount(e.target.value)}
              placeholder={t('mortgage.overpayment.targetInstallmentPlaceholder')}
              className={inputClass}
            />
            <p className="mt-1 text-xs text-light-600 dark:text-gray-400">
              {t('mortgage.overpayment.targetInstallmentHint')}
            </p>
          </div>
        </div>

        {error && (
          <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl">
            <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
          </div>
        )}

        <button
          type="submit"
          disabled={loading}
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
            <span>{t('mortgage.overpayment.submitButton')}</span>
          )}
        </button>
      </form>
    </div>
  );
}
