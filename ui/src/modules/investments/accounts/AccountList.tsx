import { useState, useEffect, useCallback, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { getAccounts, deactivateAccount, reorderAccounts } from '../../../api/investments/endpoints';
import type { AccountDto } from '../../../api/investments/models';
import { formatPln, formatForeign, ACCOUNT_TYPE_LABELS, LIQUIDITY_TYPE_LABELS } from '../shared/helpers';

interface Props {
  onSelectAccount: (account: AccountDto) => void;
  onCreateNew?: () => void;
  onTransfer?: () => void;
  refreshKey?: number;
  isConfigMode?: boolean;
}

export function AccountList({ onSelectAccount, onCreateNew, onTransfer, refreshKey, isConfigMode = false }: Props) {
  const { t } = useTranslation();
  const [accounts, setAccounts] = useState<AccountDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // DnD state
  const [draggingId, setDraggingId] = useState<number | null>(null);
  const [dragOverId, setDragOverId] = useState<number | null>(null);
  const dragOrder = useRef<number[]>([]);

  const load = useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await getAccounts();
      setAccounts(data);
      dragOrder.current = data.filter(a => a.isActive && !a.isReadOnly).map(a => a.id);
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

  // Drag & drop handlers
  const handleDragStart = (id: number) => {
    setDraggingId(id);
    const ownActive = accounts.filter(a => a.isActive && !a.isReadOnly);
    dragOrder.current = ownActive.map(a => a.id);
  };

  const handleDragOver = (e: React.DragEvent, targetId: number) => {
    e.preventDefault();
    if (draggingId === null || draggingId === targetId) return;
    setDragOverId(targetId);

    const order = [...dragOrder.current];
    const fromIdx = order.indexOf(draggingId);
    const toIdx = order.indexOf(targetId);
    if (fromIdx === -1 || toIdx === -1) return;
    order.splice(fromIdx, 1);
    order.splice(toIdx, 0, draggingId);
    dragOrder.current = order;

    setAccounts(prev => {
      const ownActive = prev.filter(a => a.isActive && !a.isReadOnly);
      const reordered = order.map(id => ownActive.find(a => a.id === id)!).filter(Boolean);
      return [
        ...reordered,
        ...prev.filter(a => !a.isActive || a.isReadOnly),
      ];
    });
  };

  const handleDrop = async () => {
    setDraggingId(null);
    setDragOverId(null);
    try {
      await reorderAccounts({ orderedIds: dragOrder.current });
    } catch {
      setError(t('common.error'));
      await load();
    }
  };

  const active = accounts.filter(a => a.isActive);
  const inactive = accounts.filter(a => !a.isActive);
  const ownActive = active.filter(a => !a.isReadOnly);

  // CONFIG MODE — drag & drop list
  if (isConfigMode) {
    return (
      <div className="space-y-6">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="text-xl font-black text-dark-900 dark:text-white">{t('investments.accounts.title')}</h2>
          {onCreateNew && (
            <button
              type="button"
              onClick={onCreateNew}
              className="flex items-center gap-2 rounded-xl bg-dark-900 px-4 py-2 text-sm font-bold text-white dark:bg-primary-500 dark:text-black"
            >
              <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
              </svg>
              {t('investments.accounts.addNew')}
            </button>
          )}
        </div>

        {loading && <p className="text-sm text-light-500">{t('common.processing')}</p>}
        {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}

        {ownActive.length > 0 && (
          <div className="space-y-1">
            <p className="mb-2 text-xs font-bold uppercase tracking-widest text-light-500 dark:text-gray-500">
              {t('investments.accounts.dragHint')}
            </p>
            {ownActive.map(account => (
              <div
                key={account.id}
                draggable
                onDragStart={() => handleDragStart(account.id)}
                onDragOver={e => handleDragOver(e, account.id)}
                onDrop={handleDrop}
                onDragEnd={() => { setDraggingId(null); setDragOverId(null); }}
                className={`flex cursor-grab items-center gap-4 rounded-xl border bg-white/50 px-4 py-3 transition-all dark:bg-dark-900/50 ${
                  draggingId === account.id
                    ? 'opacity-40 scale-[0.98] border-primary-500/50'
                    : dragOverId === account.id
                    ? 'border-primary-500/60 shadow-md'
                    : 'border-light-200 dark:border-dark-700'
                }`}
              >
                <svg className="h-5 w-5 shrink-0 text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M4 8h16M4 16h16" />
                </svg>
                <div className="flex-1 min-w-0">
                  <p className="font-bold text-dark-900 dark:text-white truncate">{account.name}</p>
                  <p className="text-xs text-light-500 dark:text-gray-500">
                    {ACCOUNT_TYPE_LABELS[account.accountType] ?? account.accountType} · {account.currency}
                  </p>
                </div>
                <p className="text-sm font-bold tabular-nums text-dark-900 dark:text-white">{formatPln(account.currentValuePln)}</p>
                <button
                  type="button"
                  onClick={() => onSelectAccount(account)}
                  className="rounded-lg px-3 py-1.5 text-xs font-bold text-primary-600 hover:bg-primary-50 dark:text-primary-400 dark:hover:bg-primary-900/20"
                >
                  {t('common.edit')}
                </button>
                <button
                  type="button"
                  onClick={e => handleDeactivate(account.id, e)}
                  className="rounded-lg p-1.5 text-light-400 hover:bg-red-50 hover:text-red-500 dark:text-gray-600 dark:hover:bg-red-900/20 dark:hover:text-red-400"
                  aria-label={t('investments.accounts.deactivate')}
                >
                  <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                  </svg>
                </button>
              </div>
            ))}
          </div>
        )}

        {inactive.length > 0 && (
          <details>
            <summary className="cursor-pointer text-sm font-bold text-light-500 hover:text-dark-700 dark:text-gray-500 dark:hover:text-gray-300">
              {t('investments.accounts.showInactive', { count: inactive.length })}
            </summary>
            <div className="mt-3 space-y-1">
              {inactive.map(account => (
                <div key={account.id} className="flex items-center gap-4 rounded-xl border border-light-200 bg-light-50/30 px-4 py-3 opacity-50 dark:border-dark-700 dark:bg-dark-900/30">
                  <div className="flex-1">
                    <p className="font-bold text-dark-700 dark:text-gray-300">{account.name}</p>
                    <p className="text-xs text-light-500">{ACCOUNT_TYPE_LABELS[account.accountType]} · {account.currency}</p>
                  </div>
                </div>
              ))}
            </div>
          </details>
        )}

        {!loading && ownActive.length === 0 && (
          <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.accounts.empty')}</p>
        )}
      </div>
    );
  }

  // ANALYSIS MODE — card grid
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-2xl font-black tracking-tight text-dark-900 dark:text-white">
          {t('investments.accounts.title')}
        </h2>
        {onTransfer && (
          <button
            type="button"
            onClick={onTransfer}
            className="flex items-center gap-2 px-3 py-2 border-2 border-primary-600/30 dark:border-primary-500/30 text-primary-700 dark:text-primary-400 font-bold rounded-xl hover:border-primary-600/60 dark:hover:border-primary-500/60 transition-all duration-200"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M7 16V4m0 0L3 8m4-4l4 4m6 0v12m0 0l4-4m-4 4l-4-4" />
            </svg>
            <span>{t('investments.transfer.title')}</span>
          </button>
        )}
      </div>

      {loading && <p className="text-sm text-light-500 dark:text-gray-400">{t('common.processing')}</p>}
      {error && <p className="text-sm text-red-600 dark:text-red-400">{error}</p>}
      {!loading && active.length === 0 && <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.accounts.empty')}</p>}

      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
        {active.map(account => (
          <button
            key={account.id}
            type="button"
            onClick={() => onSelectAccount(account)}
            className="group relative overflow-hidden rounded-xl border border-primary-600/20 bg-white/30 p-5 text-left transition-colors hover:border-primary-600/35 dark:border-primary-500/20 dark:bg-dark-900/25"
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
            {account.isReadOnly && (
              <span className="absolute right-3 top-3 rounded-full bg-light-200 px-2 py-0.5 text-[10px] font-bold dark:bg-dark-700 dark:text-gray-400">
                RO
              </span>
            )}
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
              <div key={account.id} className="rounded-xl border border-light-200 bg-light-50/30 p-4 opacity-60 dark:border-dark-700 dark:bg-dark-900/30">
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

