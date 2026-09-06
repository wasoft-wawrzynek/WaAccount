import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getLoans, createLoan } from '../../../api/investments/endpoints';
import type { SelfLoanDto } from '../../../api/investments/models';
import { formatPln, inputClass, labelClass } from '../shared/helpers';
import { AppNumberInput } from '../../../components/ui/AppNumberInput';

interface Props {
  onSelectLoan: (loan: SelfLoanDto) => void;
  refreshKey?: number;
}

export function LoanList({ onSelectLoan, refreshKey }: Props) {
  const { t } = useTranslation();
  const [loans, setLoans] = useState<SelfLoanDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [showForm, setShowForm] = useState(false);
  const [name, setName] = useState('');
  const [rate, setRate] = useState('2');
  const [saving, setSaving] = useState(false);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      const data = await getLoans();
      setLoans(data);
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [t]);

  useEffect(() => { load(); }, [load, refreshKey]);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      await createLoan({ name, interestRatePercent: Number(rate) });
      setName(''); setRate('2'); setShowForm(false);
      await load();
    } catch {
      setError(t('common.error'));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between gap-3">
        <h2 className="text-2xl font-black tracking-tight text-dark-900 dark:text-white">{t('investments.loans.title')}</h2>
        <button
          type="button"
          onClick={() => setShowForm(s => !s)}
          className="rounded-xl bg-dark-900 px-4 py-2 text-sm font-bold text-white dark:bg-primary-500 dark:text-black"
        >
          {t('investments.loans.addNew')}
        </button>
      </div>

      {showForm && (
        <form onSubmit={handleCreate} className="max-w-sm space-y-4 rounded-lg border border-light-200 bg-white/30 p-5 dark:border-dark-700 dark:bg-dark-900/25">
          <div>
            <label className={labelClass}>{t('investments.loans.name')}</label>
            <input className={inputClass} value={name} onChange={e => setName(e.target.value)} required />
          </div>
          <div>
            <label className={labelClass}>{t('investments.loans.interestRate')}</label>
            <AppNumberInput step="0.1" min="0" className={inputClass} value={rate} onChange={e => setRate(e.target.value)} required />
          </div>
          {error && <p className="text-sm text-red-600">{error}</p>}
          <div className="flex gap-3">
            <button type="submit" disabled={saving} className="rounded-xl bg-dark-900 px-5 py-2.5 text-sm font-bold text-white disabled:opacity-50 dark:bg-primary-500 dark:text-black">
              {saving ? t('common.saving') : t('common.add')}
            </button>
            <button type="button" onClick={() => setShowForm(false)} className="rounded-xl border border-light-300 px-5 py-2.5 text-sm font-bold text-dark-700 dark:border-dark-600 dark:text-gray-300">
              {t('common.cancel')}
            </button>
          </div>
        </form>
      )}

      {loading && <p className="text-sm text-light-500">{t('common.processing')}</p>}

      {!loading && loans.length === 0 && (
        <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.loans.empty')}</p>
      )}

      <div className="grid gap-3 sm:grid-cols-2">
        {loans.map(loan => (
          <button
            key={loan.id}
            type="button"
            onClick={() => onSelectLoan(loan)}
            className="rounded-lg border border-primary-600/20 bg-white/30 p-5 text-left transition-colors hover:border-primary-600/35 dark:border-primary-500/20 dark:bg-dark-900/25"
          >
            <div className="flex items-start justify-between gap-3">
              <p className="font-black text-dark-900 dark:text-white">{loan.name}</p>
              <span className={`rounded-lg px-2 py-0.5 text-xs font-bold ${loan.isActive ? 'bg-green-100 text-green-700 dark:bg-green-900/30 dark:text-green-400' : 'bg-light-100 text-light-500 dark:bg-dark-700 dark:text-gray-500'}`}>
                {loan.isActive ? t('investments.loans.active') : t('investments.loans.inactive')}
              </span>
            </div>
            <p className={`mt-3 text-2xl font-black tabular-nums ${loan.currentBalance > 0 ? 'text-red-600 dark:text-red-400' : 'text-dark-900 dark:text-white'}`}>
              {formatPln(loan.currentBalance)}
            </p>
            <p className="mt-1 text-xs text-light-500 dark:text-gray-500">{t('investments.loans.rate', { rate: loan.interestRatePercent })}</p>
          </button>
        ))}
      </div>
    </div>
  );
}
