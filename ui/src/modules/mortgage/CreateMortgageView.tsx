import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { createMortgage } from '../../api/mortgage/endpoints';
import type { CreateMortgageRequest, CreateMortgageDisbursement, WiborFrequency } from '../../api/mortgage/models';
import type { ApiError } from '../../api';

interface Props {
  onCreated: (id: number) => void;
  onBack: () => void;
}

export function CreateMortgageView({ onCreated, onBack }: Props) {
  const { t } = useTranslation();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const [name, setName] = useState('');
  const [totalInstallments, setTotalInstallments] = useState('360');
  const [gracePeriodMonths, setGracePeriodMonths] = useState('0');
  const [wiborFrequency, setWiborFrequency] = useState<WiborFrequency>(3);
  const [bankMargin, setBankMargin] = useState('');
  const [initialWiborRate, setInitialWiborRate] = useState('');
  const [installmentDay, setInstallmentDay] = useState('10');
  const [loanStartDate, setLoanStartDate] = useState('');
  const [disbursements, setDisbursements] = useState<Array<{ amount: string }>>([
    { amount: '' }
  ]);

  const addDisbursement = () => setDisbursements([...disbursements, { amount: '' }]);
  const removeDisbursement = (index: number) => setDisbursements(disbursements.filter((_, i) => i !== index));
  const updateDisbursement = (index: number, value: string) => {
    const updated = [...disbursements];
    updated[index] = { amount: value };
    setDisbursements(updated);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError('');

    try {
      const request: CreateMortgageRequest = {
        name,
        totalInstallments: parseInt(totalInstallments, 10),
        gracePeriodMonths: parseInt(gracePeriodMonths, 10),
        wiborFrequency,
        bankMargin: parseFloat(bankMargin) / 100,
        initialWiborRate: parseFloat(initialWiborRate) / 100,
        installmentDay: parseInt(installmentDay, 10),
        loanStartDate: new Date(loanStartDate).toISOString(),
        disbursements: disbursements.map((disbursement): CreateMortgageDisbursement => ({
          amount: parseFloat(disbursement.amount)
        }))
      };

      const result = await createMortgage(request);
      onCreated(result.id);
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  };

  const inputClass = "w-full px-4 py-3 bg-light-100/50 dark:bg-black/40 border-2 border-light-300 dark:border-dark-600 rounded-xl focus:ring-4 focus:ring-primary-600/30 dark:focus:ring-primary-500/50 focus:border-primary-600 dark:focus:border-primary-500 text-dark-900 dark:text-white placeholder-light-500 dark:placeholder-gray-500 transition-all duration-300 font-medium hover:border-light-400 dark:hover:border-dark-500";
  const labelClass = "block text-sm font-bold text-dark-900 dark:text-primary-500 uppercase tracking-wide mb-2";

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button
          type="button"
          onClick={onBack}
          className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all duration-300"
        >
          <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
        </button>
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('mortgage.create.title')}
        </h2>
      </div>

      <form onSubmit={handleSubmit} className="space-y-6">
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-6">
          <div className="sm:col-span-2">
            <label className={labelClass}>{t('mortgage.create.nameLabel')}</label>
            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder={t('mortgage.create.namePlaceholder')}
              required
              className={inputClass}
            />
          </div>

          <div>
            <label className={labelClass}>{t('mortgage.create.totalInstallmentsLabel')}</label>
            <input
              type="number"
              min="1"
              max="600"
              value={totalInstallments}
              onChange={(e) => setTotalInstallments(e.target.value)}
              required
              className={inputClass}
            />
          </div>

          <div>
            <label className={labelClass}>{t('mortgage.create.gracePeriodMonthsLabel')}</label>
            <input
              type="number"
              min="0"
              max="60"
              value={gracePeriodMonths}
              onChange={(e) => setGracePeriodMonths(e.target.value)}
              required
              className={inputClass}
            />
          </div>

          <div>
            <label className={labelClass}>{t('mortgage.create.installmentDayLabel')}</label>
            <input
              type="number"
              min="1"
              max="28"
              value={installmentDay}
              onChange={(e) => setInstallmentDay(e.target.value)}
              required
              className={inputClass}
            />
          </div>

          <div>
            <label className={labelClass}>{t('mortgage.create.loanStartDateLabel')}</label>
            <input
              type="date"
              value={loanStartDate}
              onChange={(e) => setLoanStartDate(e.target.value)}
              required
              className={inputClass}
            />
          </div>

          <div>
            <label className={labelClass}>{t('mortgage.create.bankMarginLabel')}</label>
            <div className="relative">
              <input
                type="number"
                step="0.001"
                min="0"
                max="100"
                value={bankMargin}
                onChange={(e) => setBankMargin(e.target.value)}
                placeholder="e.g. 2.1"
                required
                className={inputClass + " pr-8"}
              />
              <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">%</span>
            </div>
          </div>

          <div>
            <label className={labelClass}>{t('mortgage.create.initialWiborRateLabel')}</label>
            <div className="relative">
              <input
                type="number"
                step="0.001"
                min="0"
                max="100"
                value={initialWiborRate}
                onChange={(e) => setInitialWiborRate(e.target.value)}
                placeholder="e.g. 5.82"
                required
                className={inputClass + " pr-8"}
              />
              <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">%</span>
            </div>
          </div>

          <div className="sm:col-span-2">
            <label className={labelClass}>{t('mortgage.create.wiborFrequencyLabel')}</label>
            <select
              value={wiborFrequency}
              onChange={(e) => setWiborFrequency(parseInt(e.target.value, 10) as WiborFrequency)}
              className={inputClass}
            >
              <option value={1}>{t('mortgage.create.wiborFrequency.wibor1m')}</option>
              <option value={3}>{t('mortgage.create.wiborFrequency.wibor3m')}</option>
              <option value={6}>{t('mortgage.create.wiborFrequency.wibor6m')}</option>
            </select>
          </div>
        </div>

        <div className="space-y-4">
          <div className="flex items-center justify-between">
            <div>
              <h3 className="text-lg font-bold text-dark-900 dark:text-primary-400">
                {t('mortgage.create.tranchesTitle')}
              </h3>
              <p className="text-sm text-light-600 dark:text-gray-400 mt-0.5">
                {t('mortgage.create.tranchesHint')}
              </p>
            </div>
            <button
              type="button"
              onClick={addDisbursement}
              className="flex items-center gap-1 text-sm font-bold text-primary-600 dark:text-primary-400 hover:text-primary-700 dark:hover:text-primary-300 transition-colors"
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
              </svg>
              {t('mortgage.create.addTranche')}
            </button>
          </div>

          {disbursements.map((disbursement, index) => (
            <div key={index} className="flex gap-4 items-end p-4 bg-light-100/50 dark:bg-black/20 rounded-xl border border-light-300/50 dark:border-dark-600/50">
              <div className="flex-1">
                <label className={labelClass}>{t('mortgage.create.trancheAmountLabel')}</label>
                <input
                  type="number"
                  min="1"
                  step="0.01"
                  value={disbursement.amount}
                  onChange={(e) => updateDisbursement(index, e.target.value)}
                  placeholder="500000"
                  required
                  className={inputClass}
                />
              </div>
              {disbursements.length > 1 && (
                <button
                  type="button"
                  onClick={() => removeDisbursement(index)}
                  className="h-12 w-10 flex items-center justify-center rounded-xl text-red-500 hover:bg-red-100/50 dark:hover:bg-red-500/10 transition-colors"
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                  </svg>
                </button>
              )}
            </div>
          ))}
        </div>

        {error && (
          <div className="p-4 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-xl">
            <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
          </div>
        )}

        <button
          type="submit"
          disabled={loading}
          className="w-full relative group overflow-hidden bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-black py-5 px-8 rounded-xl shadow-2xl shadow-primary-500/30 hover:shadow-primary-500/50 transform hover:scale-[1.02] active:scale-[0.98] transition-all duration-300 disabled:opacity-50 disabled:cursor-not-allowed disabled:transform-none flex items-center justify-center gap-3 text-lg"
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
            <span>{t('mortgage.create.submitButton')}</span>
          )}
        </button>
      </form>
    </div>
  );
}
