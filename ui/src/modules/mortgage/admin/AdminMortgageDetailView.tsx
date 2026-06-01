import { useEffect, useRef, useState, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getUserMortgages, assignMortgageToUser, unassignMortgageFromUser } from '../../../api/mortgage/endpoints';
import type { AdminUserListItem, UserMortgageItem } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { BackButton, BusySpinnerIcon, ErrorAlert, LoadingSpinner } from '../shared/components/EditorCommon';
import { compactInputClass } from '../shared/styles';
import { formatCurrency } from '../shared/helpers';

interface Props {
  user: AdminUserListItem;
  onBack: () => void;
}

function ProviderBadge({ provider }: { provider: string }) {
  const label = provider.charAt(0).toUpperCase() + provider.slice(1).toLowerCase();
  return (
    <span className="inline-flex items-center px-2 py-0.5 rounded-md text-xs font-semibold bg-light-200/80 dark:bg-dark-700/80 text-light-600 dark:text-gray-400 border border-light-300 dark:border-dark-600">
      {label}
    </span>
  );
}

function MortgageToggleRow({
  mortgage,
  onToggle,
  toggling,
}: {
  mortgage: UserMortgageItem;
  onToggle: (mortgage: UserMortgageItem) => void;
  toggling: boolean;
}) {
  const { t } = useTranslation();
  return (
    <div className={`flex items-center gap-3 p-3 sm:p-4 rounded-xl border transition-colors ${
      mortgage.isAssigned
        ? 'bg-primary-500/8 dark:bg-primary-500/12 border-primary-500/30 dark:border-primary-500/30'
        : 'bg-white/40 dark:bg-dark-800/40 border-primary-600/10 dark:border-primary-500/10'
    }`}>
      <div className="flex-1 min-w-0">
        <div className="flex flex-wrap items-center gap-1.5">
          <span className="text-sm font-semibold text-dark-900 dark:text-white truncate">
            {mortgage.name}
          </span>
          {mortgage.isOwner && (
            <span className="flex-shrink-0 px-1.5 py-0.5 rounded-md text-xs font-bold bg-primary-500 text-black">
              {t('mortgage.admin.detail.owner')}
            </span>
          )}
        </div>
        <div className="mt-0.5 flex flex-wrap items-center gap-x-2 gap-y-0.5 text-xs text-light-600 dark:text-gray-400">
          <span className="truncate max-w-[160px]">{mortgage.ownerDisplayName}</span>
          <span>•</span>
          <span>{formatCurrency(mortgage.totalLoanAmount)}</span>
          <span>•</span>
          <span>{t('mortgage.list.installments', { count: mortgage.totalInstallments })}</span>
        </div>
      </div>

      <button
        type="button"
        role="switch"
        aria-checked={mortgage.isAssigned}
        disabled={toggling || mortgage.isOwner}
        onClick={() => onToggle(mortgage)}
        title={mortgage.isOwner ? t('mortgage.admin.detail.ownerCannotRemove') : undefined}
        className={`relative flex-shrink-0 w-11 h-6 rounded-full transition-colors focus:outline-none focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:ring-offset-2 disabled:opacity-60 disabled:cursor-not-allowed ${
          mortgage.isAssigned
            ? 'bg-primary-500'
            : 'bg-light-300 dark:bg-dark-600'
        }`}
      >
        {toggling ? (
          <span className="absolute inset-0 flex items-center justify-center">
            <BusySpinnerIcon />
          </span>
        ) : (
          <span className={`absolute top-0.5 left-0.5 w-5 h-5 rounded-full bg-white shadow-sm transition-transform ${
            mortgage.isAssigned ? 'translate-x-5' : 'translate-x-0'
          }`} />
        )}
      </button>
    </div>
  );
}

export function AdminUserDetailView({ user, onBack }: Props) {
  const { t } = useTranslation();
  const [mortgages, setMortgages] = useState<UserMortgageItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [actionError, setActionError] = useState('');
  const [togglingIds, setTogglingIds] = useState<Set<number>>(new Set());
  const [filter, setFilter] = useState('');
  const [debouncedFilter, setDebouncedFilter] = useState('');
  const debounceTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const loadMortgages = useCallback(async (currentFilter: string) => {
    try {
      setLoading(true);
      const data = await getUserMortgages(user.userId, currentFilter || undefined);
      setMortgages(data);
      setError('');
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      setLoading(false);
    }
  }, [user.userId, t]);

  useEffect(() => {
    if (debounceTimer.current) clearTimeout(debounceTimer.current);
    debounceTimer.current = setTimeout(() => setDebouncedFilter(filter), 300);
    return () => { if (debounceTimer.current) clearTimeout(debounceTimer.current); };
  }, [filter]);

  useEffect(() => {
    loadMortgages(debouncedFilter);
  }, [debouncedFilter, loadMortgages]);

  const handleToggle = async (mortgage: UserMortgageItem) => {
    if (togglingIds.has(mortgage.mortgageId) || mortgage.isOwner) return;

    const wasAssigned = mortgage.isAssigned;

    setTogglingIds(prev => new Set(prev).add(mortgage.mortgageId));
    setActionError('');
    // Optimistic update
    setMortgages(prev => prev.map(m =>
      m.mortgageId === mortgage.mortgageId ? { ...m, isAssigned: !wasAssigned } : m
    ));

    try {
      if (wasAssigned) {
        await unassignMortgageFromUser(user.userId, mortgage.mortgageId);
      } else {
        await assignMortgageToUser(user.userId, mortgage.mortgageId);
      }
    } catch (err) {
      // Revert optimistic update
      setMortgages(prev => prev.map(m =>
        m.mortgageId === mortgage.mortgageId ? { ...m, isAssigned: wasAssigned } : m
      ));
      setActionError((err as ApiError).message || t('common.error'));
    } finally {
      setTogglingIds(prev => {
        const next = new Set(prev);
        next.delete(mortgage.mortgageId);
        return next;
      });
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <BackButton onClick={onBack} />
        <div className="flex-1 min-w-0">
          <div className="text-xs font-bold uppercase tracking-wider text-primary-600 dark:text-primary-500 mb-0.5">
            {t('mortgage.admin.detail.eyebrow')}
          </div>
          <h2 className="text-xl font-black text-dark-900 dark:text-primary-400 truncate">
            {user.displayName}
          </h2>
        </div>
      </div>

      <div className="p-4 bg-light-100/50 dark:bg-black/30 rounded-xl border border-primary-600/15 dark:border-primary-500/15">
        <div className="flex flex-wrap items-center gap-2 text-sm text-light-600 dark:text-gray-400">
          <ProviderBadge provider={user.identityProvider} />
          <span>•</span>
          <span>{t('mortgage.admin.mortgageCount', { count: user.mortgageCount })}</span>
        </div>
      </div>

      {actionError && <ErrorAlert message={actionError} />}

      <div className="space-y-3">
        <h3 className="text-sm font-bold uppercase tracking-wider text-dark-700 dark:text-gray-300">
          {t('mortgage.admin.detail.mortgagesTitle')}
        </h3>

        <div className="relative">
          <svg className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-light-500 dark:text-gray-500 pointer-events-none" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
          <input
            type="text"
            value={filter}
            onChange={e => setFilter(e.target.value)}
            placeholder={t('mortgage.admin.detail.filterPlaceholder')}
            className={`${compactInputClass} pl-9`}
          />
        </div>

        {loading ? (
          <LoadingSpinner />
        ) : error ? (
          <ErrorAlert message={error} />
        ) : mortgages.length === 0 ? (
          <div className="text-center py-10 space-y-2">
            <svg className="w-10 h-10 mx-auto text-light-400 dark:text-gray-600" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
            </svg>
            <p className="text-sm text-light-600 dark:text-gray-400">{t('mortgage.admin.detail.noMortgages')}</p>
          </div>
        ) : (
          <div className="space-y-2">
            {mortgages.map(mortgage => (
              <MortgageToggleRow
                key={mortgage.mortgageId}
                mortgage={mortgage}
                onToggle={handleToggle}
                toggling={togglingIds.has(mortgage.mortgageId)}
              />
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
