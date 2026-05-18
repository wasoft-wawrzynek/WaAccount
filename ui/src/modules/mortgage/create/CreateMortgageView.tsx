import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { createMortgage } from '../../../api/mortgage/endpoints';
import type { CreateMortgageRequest, CreateMortgageDisbursement, WiborFrequency } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { BusySpinnerIcon, BackButton, ErrorAlert } from '../shared/components/EditorCommon';
import { AppSelect } from '../../../components/ui/AppSelect';
import { inputClass, labelClass } from '../shared/styles';
import { MortgageDisbursementsSection } from './MortgageDisbursementsSection';

interface Props {
  onCreated: (id: number, name: string) => void;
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
  const [installmentDay, setInstallmentDay] = useState('10');
  const [disbursements, setDisbursements] = useState<Array<{ amount: string }>>([{ amount: '' }]);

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
        installmentDay: parseInt(installmentDay, 10),
        disbursements: disbursements.map((d): CreateMortgageDisbursement => ({ amount: parseFloat(d.amount) }))
      };
      const createdMortgageId = await createMortgage(request);
      onCreated(createdMortgageId, name);
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <BackButton onClick={onBack} />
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
                className={inputClass + ' pr-8'}
              />
              <span className="absolute right-3 top-1/2 -translate-y-1/2 text-light-500 dark:text-gray-500 font-bold">%</span>
            </div>
          </div>

          <div className="sm:col-span-2">
            <label className={labelClass}>{t('mortgage.create.wiborFrequencyLabel')}</label>
            <AppSelect
              value={wiborFrequency}
              onChange={(val) => setWiborFrequency(parseInt(val, 10) as WiborFrequency)}
              options={[
                { value: 1, label: t('mortgage.create.wiborFrequency.wibor1m') },
                { value: 3, label: t('mortgage.create.wiborFrequency.wibor3m') },
                { value: 6, label: t('mortgage.create.wiborFrequency.wibor6m') },
              ]}
            />
          </div>
        </div>

        <MortgageDisbursementsSection
          disbursements={disbursements}
          onAdd={() => setDisbursements([...disbursements, { amount: '' }])}
          onRemove={(index) => setDisbursements(disbursements.filter((_, i) => i !== index))}
          onChange={(index, value) => {
            const updated = [...disbursements];
            updated[index] = { amount: value };
            setDisbursements(updated);
          }}
        />

        <ErrorAlert message={error} />

        <button
          type="submit"
          disabled={loading}
          className="w-full relative group overflow-hidden bg-gradient-to-r from-primary-500 via-primary-400 to-primary-500 hover:from-primary-400 hover:via-primary-500 hover:to-primary-400 text-black font-black py-5 px-8 rounded-xl shadow-2xl shadow-primary-500/30 hover:shadow-primary-500/50 transform hover:scale-[1.02] active:scale-[0.98] transition-all duration-300 disabled:opacity-50 disabled:cursor-not-allowed disabled:transform-none flex items-center justify-center gap-3 text-lg"
        >
          {loading ? (
            <>
              <BusySpinnerIcon />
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
