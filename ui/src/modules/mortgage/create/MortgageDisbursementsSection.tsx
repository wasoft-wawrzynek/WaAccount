import { useTranslation } from 'react-i18next';
import { inputClass, labelClass } from '../shared/styles';
import { IconButton } from '../../../components/ui/IconButton';
import { AppNumberInput } from '../../../components/ui/AppNumberInput';

interface DisbursementEntry {
  amount: string;
}

interface Props {
  disbursements: DisbursementEntry[];
  onAdd: () => void;
  onRemove: (index: number) => void;
  onChange: (index: number, value: string) => void;
}

export function MortgageDisbursementsSection({ disbursements, onAdd, onRemove, onChange }: Props) {
  const { t } = useTranslation();

  return (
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
          onClick={onAdd}
          className="flex items-center gap-1 text-sm font-bold text-primary-600 dark:text-primary-400 hover:text-primary-700 dark:hover:text-primary-300 transition-colors"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
          </svg>
          {t('mortgage.create.addTranche')}
        </button>
      </div>

      {disbursements.map((disbursement, index) => (
        <div
          key={index}
          className="flex gap-4 items-end p-4 bg-light-100/50 dark:bg-black/20 rounded-xl border border-light-300/50 dark:border-dark-600/50"
        >
          <div className="flex-1">
            <label className={labelClass}>{t('mortgage.create.trancheAmountLabel')}</label>
            <AppNumberInput
              min="1"
              step="0.01"
              value={disbursement.amount}
              onChange={(e) => onChange(index, e.target.value)}
              placeholder="500000"
              required
              className={inputClass}
            />
          </div>
          {disbursements.length > 1 && (
            <IconButton
              variant="danger"
              className="h-12 w-10"
              onClick={() => onRemove(index)}
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
              </svg>
            </IconButton>
          )}
        </div>
      ))}
    </div>
  );
}
