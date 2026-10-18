import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getLoans } from '../../../../api/investments/endpoints';
import type { SelfLoanDto } from '../../../../api/investments/models';
import { formatPln } from '../../shared/helpers';

interface Props {
  onSelectLoan: (loan: SelfLoanDto) => void;
  refreshKey?: number;
}

export function LoanList({ onSelectLoan, refreshKey }: Props) {
  const { t } = useTranslation();
  const [loans, setLoans] = useState<SelfLoanDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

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

  const active = loans.filter(l => l.isActive);

  if (loading) return <p className="text-sm text-light-500">{t('common.processing')}</p>;
  if (error) return <p className="text-sm text-red-600 dark:text-red-400">{error}</p>;

  return (
    <div className="grid gap-3 sm:grid-cols-2">
      {active.map(loan => (
        <button
          key={loan.id}
          type="button"
          onClick={() => onSelectLoan(loan)}
          className="rounded-xl border border-primary-600/20 bg-white/30 p-5 text-left transition-colors hover:border-primary-600/35 dark:border-primary-500/20 dark:bg-dark-900/25"
        >
          <div className="flex items-start justify-between gap-3">
            <p className="font-black text-dark-900 dark:text-white">{loan.name}</p>
            <span className="rounded-lg bg-green-100 px-2 py-0.5 text-xs font-bold text-green-700 dark:bg-green-900/30 dark:text-green-400">{t('investments.loans.active')}</span>
          </div>
          <p className={`mt-3 text-2xl font-black tabular-nums ${loan.currentBalance > 0 ? 'text-red-600 dark:text-red-400' : 'text-dark-900 dark:text-white'}`}>{formatPln(loan.currentBalance)}</p>
          <p className="mt-1 text-xs text-light-500 dark:text-gray-500">{t('investments.loans.rate', { rate: loan.interestRatePercent })}</p>
        </button>
      ))}
    </div>
  );
}
