import { useState, useEffect, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccounts, deactivateAccount } from '../../../api/investments/endpoints';
import type { AccountDto } from '../../../api/investments/models';
import { formatPln, formatForeign, ACCOUNT_TYPE_LABELS, LIQUIDITY_TYPE_LABELS } from '../shared/helpers';

interface Props {
  onSelectAccount: (account: AccountDto) => void;
  onCreateNew: () => void;
  onTransfer: () => void;
  refreshKey?: number;
}

export function AccountList({ onSelectAccount, onCreateNew, onTransfer, refreshKey }: Props) {
  const { t } = useTranslation();
  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await getAccounts();
      setAccounts(data);
    } catch {
      setError(t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [t]);

  useEffect(() => { load(); }, [load, refreshKey]);

  const handleDeactivate = async (id: number, e: React.MouseEvent) => {
    e.stopPropagation();
    if (!window.confirm(t('investments.accounts.confirmDeactivate'))) return;
    try {
      await deactivateAccount(id);
      await load();
    } catch {
      setError(t('common.error'));
    }
  };

  const active = accounts.filter(a => a.isActive);
  const inactive = accounts.filter(a => !a.isActive);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-2xl font-black tracking-tight text-dark-900 dark:text-white">
          {t('investments.accounts.title')}
        </h2>
        <div className="flex gap-2">
          <button
            type="button"
            onClick={onTransfer}
            className="rounded-xl border border-primary-600/30 bg-white/70 px-4 py-2 text-sm font-bold text-dark-700 transition-colors hover:bg-white dark:border-primary-500/30 dark:bg-dark-800/70 dark:text-gray-200 dark:hover:bg-dark-800"
          >
            {t('investments.transfer.title')}
          </button>
          <button
            type="button"
            onClick={onCreateNew}
            className="rounded-xl bg-dark-900 px-4 py-2 text-sm font-bold text-white transition-colors hover:bg-dark-800 dark:bg-primary-500 dark:text-black dark:hover:bg-primary-400"
          >
            {t('investments.accounts.addNew')}
          </button>
        </div>
      </div>

      {loading && (
        <p className="text-sm text-light-500 dark:text-gray-400">{t('common.processing')}</p>
      )}
      {error && (
        <p className="text-sm text-red-600 dark:text-red-400">{error}</p>
      )}

      {!loading && active.length === 0 && (
        <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.accounts.empty')}</p>
      )}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        {active.map(account => (
          <button
            key={account.id}
            type="button"
            onClick={() => onSelectAccount(account)}
            className="group relative overflow-hidden rounded-2xl border border-primary-600/15 bg-white/80 p-5 text-left shadow-md transition-all hover:-translate-y-0.5 hover:border-primary-600/30 hover:shadow-lg dark:border-primary-500/15 dark:bg-dark-800/80"
          >
            <div className="flex items-start justify-between gap-3">
              <div className="min-w-0">
                <p className="truncate text-base font-black text-dark-900 dark:text-white">{account.name}</p>
                <p className="mt-0.5 text-xs font-semibold uppercase tracking-wide text-light-500 dark:text-gray-500">
                  {ACCOUNT_TYPE_LABELS[account.accountType] ?? account.accountType} · {account.currency}
                </p>
              </div>
              <span className="shrink-0 rounded-lg bg-light-100 px-2 py-1 text-[11px] font-bold uppercase tracking-wide text-light-600 dark:bg-dark-700 dark:text-gray-400">
                {LIQUIDITY_TYPE_LABELS[account.liquidityType] ?? account.liquidityType}
              </span>
            </div>
            <div className="mt-4">
              <p className="text-2xl font-black tabular-nums text-dark-900 dark:text-white">
                {formatPln(account.currentValuePln)}
              </p>
              {account.currentValueForeign !== null && account.currentValueForeign !== undefined && (
                <p className="mt-0.5 text-sm text-light-500 dark:text-gray-400">
                  {formatForeign(account.currentValueForeign, account.currency)}
                </p>
              )}
            </div>
            <button
              type="button"
              onClick={(e) => handleDeactivate(account.id, e)}
              className="absolute right-3 top-3 hidden rounded-lg p-1.5 text-light-400 hover:bg-red-50 hover:text-red-500 group-hover:flex dark:text-gray-600 dark:hover:bg-red-900/20 dark:hover:text-red-400"
              aria-label={t('investments.accounts.deactivate')}
            >
              <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
              </svg>
            </button>
          </button>
        ))}
      </div>

      {inactive.length > 0 && (
        <details className="group">
          <summary className="cursor-pointer text-sm font-bold text-light-500 dark:text-gray-500 hover:text-dark-700 dark:hover:text-gray-300">
            {t('investments.accounts.showInactive', { count: inactive.length })}
          </summary>
          <div className="mt-3 grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
            {inactive.map(account => (
              <div key={account.id} className="rounded-2xl border border-light-200 bg-light-50/50 p-4 opacity-60 dark:border-dark-700 dark:bg-dark-900/50">
                <p className="font-bold text-dark-700 dark:text-gray-300">{account.name}</p>
                <p className="text-xs text-light-500 dark:text-gray-500">{ACCOUNT_TYPE_LABELS[account.accountType]} · {account.currency}</p>
              </div>
            ))}
          </div>
        </details>
      )}
    </div>
  );
}
