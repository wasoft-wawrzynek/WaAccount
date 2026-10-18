import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { SelfLoanDto } from '../../../../api/investments/models';
import { inputClass, labelClass } from '../../shared/helpers';

interface Props {
  loan?: SelfLoanDto;
  onSaved?: () => void;
  onCancel?: () => void;
}

export function LoanForm({ loan, onSaved, onCancel }: Props) {
  const { t } = useTranslation();
  const [name, setName] = useState(loan?.name ?? '');
  const [currentBalance, setCurrentBalance] = useState(loan?.currentBalance ?? 0);

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    onSaved?.();
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-4">
      <div>
        <label className={labelClass}>{t('investments.loans.name')}</label>
        <input value={name} onChange={e => setName(e.target.value)} className={inputClass} />
      </div>

      <div>
        <label className={labelClass}>{t('investments.loans.currentBalance')}</label>
        <input type="number" value={currentBalance} onChange={e => setCurrentBalance(Number(e.target.value))} className={inputClass} />
      </div>

      <div className="flex gap-3 pt-1">
        <button type="submit" className="flex-1 flex items-center justify-center gap-2 rounded-xl bg-dark-900 px-4 py-3 font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">{t('common.save')}</button>
        <button type="button" onClick={onCancel} className="rounded-xl border border-light-300 px-4 py-3 font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">{t('common.cancel')}</button>
      </div>
    </form>
  );
}
