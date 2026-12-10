import { useEffect, useRef, useState, useCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { getAdminUsers } from '../../../api/mortgage/endpoints';
import type { AdminUserListItem, PagedResult } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { BackButton, ErrorAlert, LoadingSpinner } from '../shared/components/EditorCommon';
import { compactInputClass } from '../shared/styles';

const PAGE_SIZE = 20;

interface Props {
  onSelectUser: (user: AdminUserListItem) => void;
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

export function AdminPanelView({ onSelectUser, onBack }: Props) {
  const { t } = useTranslation();
  const [items, setItems] = useState<AdminUserListItem[]>([]);
  const [hasMore, setHasMore] = useState(false);
  const [loading, setLoading] = useState(true);
  const [loadingMore, setLoadingMore] = useState(false);
  const [error, setError] = useState('');
  const [filter, setFilter] = useState('');
  const [debouncedFilter, setDebouncedFilter] = useState('');
  const sentinelRef = useRef<HTMLDivElement | null>(null);
  const debounceTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const fetchPage = useCallback(async (currentFilter: string, skip: number, replace: boolean) => {
    try {
      if (replace) setLoading(true);
      else setLoadingMore(true);

      const result: PagedResult<AdminUserListItem> = await getAdminUsers(currentFilter, skip, PAGE_SIZE);

      setItems(prev => replace ? result.items : [...prev, ...result.items]);
      setHasMore(result.hasMore);
      setError('');
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
    } finally {
      if (replace) setLoading(false);
      else setLoadingMore(false);
    }
  }, [t]);

  useEffect(() => {
    if (debounceTimer.current) clearTimeout(debounceTimer.current);
    debounceTimer.current = setTimeout(() => setDebouncedFilter(filter), 300);
    return () => { if (debounceTimer.current) clearTimeout(debounceTimer.current); };
  }, [filter]);

  useEffect(() => {
    fetchPage(debouncedFilter, 0, true);
  }, [debouncedFilter, fetchPage]);

  useEffect(() => {
    if (!sentinelRef.current || !hasMore || loadingMore) return;

    const observer = new IntersectionObserver(([entry]) => {
      if (entry.isIntersecting) {
        fetchPage(debouncedFilter, items.length, false);
      }
    }, { threshold: 0.1 });

    observer.observe(sentinelRef.current);
    return () => observer.disconnect();
  }, [hasMore, loadingMore, items.length, debouncedFilter, fetchPage]);

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <BackButton onClick={onBack} />
        <div className="flex-1 min-w-0">
          <div className="text-xs font-bold uppercase tracking-wider text-primary-600 dark:text-primary-500 mb-0.5">
            {t('mortgage.admin.eyebrow')}
          </div>
          <h2 className="text-xl font-black text-dark-900 dark:text-primary-400 truncate">
            {t('mortgage.admin.title')}
          </h2>
        </div>
      </div>

      <div className="relative">
        <svg className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-light-500 dark:text-gray-500 pointer-events-none" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
        </svg>
        <input
          type="text"
          value={filter}
          onChange={e => setFilter(e.target.value)}
          placeholder={t('mortgage.admin.filterPlaceholder')}
          className={`${compactInputClass} pl-9`}
        />
      </div>

      {loading ? (
        <LoadingSpinner />
      ) : error ? (
        <ErrorAlert message={error} />
      ) : items.length === 0 ? (
        <div className="text-center py-16 space-y-3">
          <div className="w-14 h-14 mx-auto bg-primary-600/10 dark:bg-primary-500/10 rounded-2xl flex items-center justify-center">
            <svg className="w-7 h-7 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0" />
            </svg>
          </div>
          <p className="text-light-600 dark:text-gray-400 font-medium">{t('mortgage.admin.empty')}</p>
        </div>
      ) : (
        <div className="space-y-3">
          {items.map(user => (
            <button
              key={user.userId}
              type="button"
              onClick={() => onSelectUser(user)}
              className="w-full text-left p-4 sm:p-5 bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl hover:border-primary-600/50 dark:hover:border-primary-500/50 hover:shadow-lg transition-all duration-300 group"
            >
              <div className="flex items-center gap-4">
                <div className="w-10 h-10 flex-shrink-0 rounded-full bg-primary-500/15 dark:bg-primary-500/20 flex items-center justify-center">
                  <svg className="w-5 h-5 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
                  </svg>
                </div>
                <div className="flex-1 min-w-0">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="text-sm font-bold text-dark-900 dark:text-white group-hover:text-primary-600 dark:group-hover:text-primary-400 transition-colors truncate">
                      {user.displayName}
                    </span>
                    <ProviderBadge provider={user.identityProvider} />
                  </div>
                  <div className="mt-1 flex items-center gap-1.5 text-xs text-light-600 dark:text-gray-400">
                    <svg className="w-3.5 h-3.5 flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
                    </svg>
                    <span>{t('mortgage.admin.mortgageCount', { count: user.mortgageCount })}</span>
                  </div>
                </div>
                <svg className="flex-shrink-0 w-4 h-4 text-primary-500 opacity-0 group-hover:opacity-100 transition-opacity" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 5l7 7-7 7" />
                </svg>
              </div>
            </button>
          ))}

          <div ref={sentinelRef} className="h-2" />

          {loadingMore && (
            <div className="flex justify-center py-4">
              <svg className="animate-spin h-5 w-5 text-primary-500" fill="none" viewBox="0 0 24 24">
                <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
              </svg>
            </div>
          )}

          {!hasMore && items.length > 0 && (
            <p className="text-center text-xs text-light-500 dark:text-gray-500 py-2">
              {t('mortgage.admin.allLoaded', { count: items.length })}
            </p>
          )}
        </div>
      )}
    </div>
  );
}

