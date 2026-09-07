import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getLoans } from '../../../api/investments/endpoints';
import type { SelfLoanDto } from '../../../api/investments/models';
import { formatPln } from '../shared/helpers';

interface Props {
  onSelectLoan: (loan: SelfLoanDto) => void;
  onCreateNew?: () => void;
  refreshKey?: number;
  isConfigMode?: boolean;
}

export function LoanList({ onSelectLoan, onCreateNew, refreshKey, isConfigMode = false }: Props) {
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
  const inactive = loans.filter(l => !l.isActive);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className={`font-black tracking-tight text-dark-900 dark:text-white ${isConfigMode ? 'text-xl' : 'text-2xl'}`}>
          {t('investments.loans.title')}
        </h2>
        {isConfigMode && onCreateNew && (
          <button
            type="button"
            onClick={onCreateNew}
            className="flex items-center gap-2 rounded-xl bg-dark-900 px-4 py-2 text-sm font-bold text-white dark:bg-primary-500 dark:text-black"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
            </svg>
            {t('investments.loans.addNew')}
          </button>
        )}
      </div>

      {loading && <p className="text-sm text-light-500">{t('common.processing')}</p>}
      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}
      {!loading && loans.length === 0 && (
        <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.loans.empty')}</p>
      )}

      {isConfigMode ? (
        // Config mode: row list with edit button
        <div className="space-y-1">
          {active.map(loan => (
            <div
              key={loan.id}
              className="flex items-center gap-4 rounded-xl border border-light-200 bg-white/50 px-4 py-3 dark:border-dark-700 dark:bg-dark-900/50"
            >
              <div className="flex-1 min-w-0">
                <p className="font-bold text-dark-900 dark:text-white truncate">{loan.name}</p>
                <p className="text-xs text-light-500 dark:text-gray-500">{t('investments.loans.rate', { rate: loan.interestRatePercent })}</p>
              </div>
              <p className={`text-sm font-bold tabular-nums ${loan.currentBalance > 0 ? 'text-red-600 dark:text-red-400' : 'text-dark-900 dark:text-white'}`}>
                {formatPln(loan.currentBalance)}
              </p>
              <button
                type="button"
                onClick={() => onSelectLoan(loan)}
                className="rounded-lg px-3 py-1.5 text-xs font-bold text-primary-600 hover:bg-primary-50 dark:text-primary-400 dark:hover:bg-primary-900/20"
              >
                {t('common.edit')}
              </button>
            </div>
          ))}
          {inactive.length > 0 && (
            <details className="mt-3">
              <summary className="cursor-pointer text-sm font-bold text-light-500 hover:text-dark-700 dark:text-gray-500 dark:hover:text-gray-300">
                {t('investments.loans.showInactive', { count: inactive.length })}
              </summary>
              <div className="mt-2 space-y-1">
                {inactive.map(loan => (
                  <div key={loan.id} className="flex items-center gap-4 rounded-xl border border-light-200 bg-light-50/30 px-4 py-3 opacity-50 dark:border-dark-700 dark:bg-dark-900/30">
                    <p className="font-bold text-dark-700 dark:text-gray-300 flex-1">{loan.name}</p>
                  </div>
                ))}
              </div>
            </details>
          )}
        </div>
      ) : (
        // Analysis mode: card grid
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
                <span className="rounded-lg bg-green-100 px-2 py-0.5 text-xs font-bold text-green-700 dark:bg-green-900/30 dark:text-green-400">
                  {t('investments.loans.active')}
                </span>
              </div>
              <p className={`mt-3 text-2xl font-black tabular-nums ${loan.currentBalance > 0 ? 'text-red-600 dark:text-red-400' : 'text-dark-900 dark:text-white'}`}>
                {formatPln(loan.currentBalance)}
              </p>
              <p className="mt-1 text-xs text-light-500 dark:text-gray-500">{t('investments.loans.rate', { rate: loan.interestRatePercent })}</p>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
