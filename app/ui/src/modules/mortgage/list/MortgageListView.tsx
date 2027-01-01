import { useEffect, useEffectEvent, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgages } from '../../../api/mortgage/endpoints';
import type { MortgageListItem } from '../../../api/mortgage/models';
import type { ApiError } from '../../../api';
import { formatCurrency } from '../shared/helpers';
import { LoadingSpinner, ErrorAlert } from '../shared/components/EditorCommon';
import { useAuth } from '../../../context/AuthContext';

interface Props {
  onSelectMortgage: (mortgage: MortgageListItem) => void;
  onCreateNew: () => void;
  onOpenAdmin: () => void;
  autoSelect?: boolean;
}

export function MortgageListView({ onSelectMortgage, onCreateNew, onOpenAdmin, autoSelect = false }: Props) {
  const { t } = useTranslation();
  const { user } = useAuth();
  const isAdmin = user?.userRoles?.includes('mortgage-admin') ?? false;
  const [mortgages, setMortgages] = useState<MortgageListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>('');
  const tRef = useRef(t);
  tRef.current = t;

  // Effect Event: reads the latest props without making the one-time load re-run when they change.
  const onMortgagesLoaded = useEffectEvent((data: MortgageListItem[]) => {
    if (autoSelect && data.length === 1) {
      onSelectMortgage(data[0]);
      return true;
    }
    return false;
  });

  useEffect(() => {
    let cancelled = false;

    const load = async () => {
      try {
        setLoading(true);
        const data = await getMortgages();
        if (cancelled || onMortgagesLoaded(data)) {
          return;
        }
        setMortgages(data);
      } catch (err) {
        if (!cancelled) {
          setError((err as ApiError).message || tRef.current('common.error'));
        }
      } finally {
        if (!cancelled) {
          setLoading(false);
        }
      }
    };

    load();
    return () => { cancelled = true; };
  }, []);

  if (loading) {
    return <LoadingSpinner />;
  }

  if (error) {
    return <ErrorAlert message={error} />;
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between gap-3 flex-wrap">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('mortgage.list.title')}
        </h2>
        <div className="flex items-center gap-2">
          {isAdmin && (
            <button
              type="button"
              onClick={onOpenAdmin}
              title={t('mortgage.admin.title')}
              className="flex items-center gap-2 px-3 py-2 border-2 border-primary-600/30 dark:border-primary-500/30 text-primary-700 dark:text-primary-400 font-bold rounded-xl hover:border-primary-600/60 dark:hover:border-primary-500/60 hover:bg-primary-600/5 dark:hover:bg-primary-500/5 transition-all duration-200"
            >
              <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
              </svg>
              <span className="hidden sm:inline">{t('mortgage.admin.title')}</span>
            </button>
          )}
          <button
            type="button"
            onClick={onCreateNew}
            className="flex items-center gap-2 px-4 py-2 bg-gradient-to-r from-primary-500 to-primary-400 text-black font-bold rounded-xl shadow-lg hover:from-primary-400 hover:to-primary-500 transition-all duration-300"
          >
            <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
            </svg>
            <span className="hidden sm:inline">{t('mortgage.list.createButton')}</span>
          </button>
        </div>
      </div>

      {mortgages.length === 0 ? (
        <div className="text-center py-16 space-y-4">
          <div className="w-16 h-16 mx-auto bg-primary-600/20 dark:bg-primary-500/20 rounded-2xl flex items-center justify-center">
            <svg className="w-8 h-8 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M3 12l2-2m0 0l7-7 7 7M5 10v10a1 1 0 001 1h3m10-11l2 2m-2-2v10a1 1 0 01-1 1h-3m-6 0a1 1 0 001-1v-4a1 1 0 011-1h2a1 1 0 011 1v4a1 1 0 001 1m-6 0h6" />
            </svg>
          </div>
          <p className="text-light-600 dark:text-gray-400 font-medium">{t('mortgage.list.empty')}</p>
          <button
            type="button"
            onClick={onCreateNew}
            className="inline-flex items-center gap-2 px-6 py-3 bg-gradient-to-r from-primary-500 to-primary-400 text-black font-bold rounded-xl shadow-lg hover:from-primary-400 hover:to-primary-500 transition-all duration-300"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
            </svg>
            {t('mortgage.list.createFirst')}
          </button>
        </div>
      ) : (
        <div className="grid gap-4">
          {mortgages.map((mortgage) => (
            <button
              key={mortgage.id}
              type="button"
              onClick={() => onSelectMortgage(mortgage)}
              className="w-full text-left p-6 bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl hover:border-primary-600/50 dark:hover:border-primary-500/50 hover:shadow-lg transition-all duration-300 group"
            >
              <div className="flex items-center justify-between gap-3">
                <div className="space-y-1">
                  <h3 className="text-lg font-bold text-dark-900 dark:text-white group-hover:text-primary-600 dark:group-hover:text-primary-400 transition-colors">
                    {mortgage.name}
                  </h3>
                  <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm text-light-600 dark:text-gray-400">
                    <span>{t('mortgage.list.installments', { count: mortgage.totalInstallments })}</span>
                    <span>•</span>
                    <span>{formatCurrency(mortgage.totalLoanAmount)}</span>
                  </div>
                </div>
                <svg className="w-5 h-5 text-primary-500 opacity-0 group-hover:opacity-100 transition-opacity" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 5l7 7-7 7" />
                </svg>
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
