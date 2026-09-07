import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { createLoan } from '../../../api/investments/endpoints';
import { inputClass, labelClass } from '../shared/helpers';
import { AppNumberInput } from '../../../components/ui/AppNumberInput';

interface Props {
  onSaved: () => void;
  onCancel: () => void;
}

export function LoanForm({ onSaved, onCancel }: Props) {
  const { t } = useTranslation();
  const [name, setName] = useState('');
  const [rate, setRate] = useState('2');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      await createLoan({ name, interestRatePercent: Number(rate) });
      onSaved();
    } catch {
      setError(t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="rounded-2xl border border-light-200 bg-white/50 p-8 shadow-sm dark:border-dark-700 dark:bg-dark-900/50">
      <div className="mb-8 flex items-center gap-4">
        <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-primary-500/10 dark:bg-primary-500/20">
          <svg className="h-6 w-6 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
          </svg>
        </div>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-white">{t('investments.loans.addNew')}</h2>
          <p className="mt-1 text-sm text-light-500 dark:text-gray-400">{t('investments.loans.addNewHint')}</p>
        </div>
      </div>

      <form onSubmit={handleSubmit} className="space-y-6">
        <div className="grid gap-5 sm:grid-cols-2">
          <div>
            <label className={labelClass}>{t('investments.loans.name')}</label>
            <input className={inputClass} value={name} onChange={e => setName(e.target.value)} required autoFocus />
          </div>
          <div>
            <label className={labelClass}>{t('investments.loans.interestRate')}</label>
            <AppNumberInput step="0.1" min="0" className={inputClass} value={rate} onChange={e => setRate(e.target.value)} required />
            <p className="mt-1.5 text-xs text-light-500 dark:text-gray-500">{t('investments.loans.interestRateHint')}</p>
          </div>
        </div>

        {error && (
          <p className="rounded-lg bg-red-50 px-4 py-3 text-sm font-medium text-red-700 dark:bg-red-900/20 dark:text-red-400">
            {error}
          </p>
        )}

        <div className="flex gap-3 pt-2">
          <button
            type="submit"
            disabled={saving}
            className="flex items-center gap-2 rounded-xl bg-dark-900 px-6 py-3 font-bold text-white transition-colors hover:bg-dark-800 disabled:opacity-50 dark:bg-primary-500 dark:text-black dark:hover:bg-primary-400"
          >
            {saving && (
              <svg className="h-4 w-4 animate-spin" fill="none" viewBox="0 0 24 24">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4z" />
              </svg>
            )}
            {saving ? t('common.saving') : t('common.save')}
          </button>
          <button
            type="button"
            onClick={onCancel}
            className="rounded-xl border border-light-300 px-6 py-3 font-bold text-dark-700 transition-colors hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800"
          >
            {t('common.cancel')}
          </button>
        </div>
      </form>
    </div>
  );
}
