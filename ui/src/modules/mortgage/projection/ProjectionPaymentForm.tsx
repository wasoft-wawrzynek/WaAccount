import { useTranslation } from 'react-i18next';
import { ErrorAlert } from '../shared/components/EditorCommon';
import { AppButton } from '../../../components/ui/AppButton';

export function ProjectionPaymentForm({
  monthlyPayment,
  generating,
  generateError,
  onChange,
  onGenerate,
}: {
  monthlyPayment: string;
  generating: boolean;
  generateError: string;
  onChange: (value: string) => void;
  onGenerate: () => void;
}) {
  const { t } = useTranslation();

  return (
    <div className="bg-white/30 dark:bg-dark-800/40 border border-primary-600/20 dark:border-primary-500/15 rounded-2xl p-5 space-y-4">
      <p className="text-sm font-semibold text-dark-700 dark:text-gray-300">{t('mortgage.projection.inputHint')}</p>
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <div className="flex-1">
          <label className="block text-xs font-bold text-dark-500 dark:text-gray-400 mb-1" htmlFor="monthly-payment-input">
            {t('mortgage.projection.monthlyPaymentLabel')}
          </label>
          <div className="relative">
            <input
              id="monthly-payment-input"
              type="number"
              min="0"
              step="100"
              value={monthlyPayment}
              onChange={(event) => onChange(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === 'Enter') {
                  onGenerate();
                }
              }}
              placeholder="0.00"
              className="w-full px-3 py-2 pr-14 text-lg font-bold rounded-xl border border-primary-600/30 dark:border-primary-500/20 bg-white/60 dark:bg-dark-900/60 text-dark-900 dark:text-gray-100 focus:outline-none focus:ring-2 focus:ring-primary-500/40"
            />
            <span className="absolute right-3 top-1/2 -translate-y-1/2 text-sm font-bold text-dark-400 dark:text-gray-500 pointer-events-none">PLN</span>
          </div>
        </div>
        <button
          type="button"
          onClick={onGenerate}
          disabled={!monthlyPayment || parseFloat(monthlyPayment) <= 0 || generating}
          className="inline-flex h-[46px] w-full items-center justify-center rounded-xl px-5 text-sm font-bold text-black transition-colors bg-primary-600 hover:bg-primary-700 disabled:cursor-not-allowed disabled:opacity-40 sm:w-56 sm:flex-none"
        >
          {generating ? t('common.processing') : t('mortgage.projection.generateButton')}
        </button>
      </div>
      {generateError && <ErrorAlert message={generateError} />}
    </div>
  );
}
