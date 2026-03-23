import { useEffect, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { getMortgages } from '../../api/mortgage/endpoints';
import type { MortgageListItem } from '../../api/mortgage/models';
import type { ApiError } from '../../api';

interface Props {
  onSelectMortgage: (mortgage: MortgageListItem) => void;
  onCreateNew: () => void;
}

const formatCurrency = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' }).format(value);

export function MortgageListView({ onSelectMortgage, onCreateNew }: Props) {
  const { t } = useTranslation();
  const [mortgages, setMortgages] = useState<MortgageListItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>('');
  const tRef = useRef(t);
  tRef.current = t;

  useEffect(() => {
    const load = async () => {
      try {
        setLoading(true);
        const data = await getMortgages();
        setMortgages(data);
      } catch (err) {
        setError((err as ApiError).message || tRef.current('common.error'));
      } finally {
        setLoading(false);
      }
    };

    load();
  }, []);

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <svg className="animate-spin h-8 w-8 text-primary-500" fill="none" viewBox="0 0 24 24">
          <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
          <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
        </svg>
      </div>
    );
  }

  if (error) {
    return (
      <div className="p-6 bg-red-100/60 dark:bg-red-500/10 border-2 border-red-400/50 dark:border-red-500/50 rounded-2xl">
        <p className="text-red-700 dark:text-red-300 font-semibold">{error}</p>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">
          {t('mortgage.list.title')}
        </h2>
        <button
          type="button"
          onClick={onCreateNew}
          className="flex items-center gap-2 px-4 py-2 bg-gradient-to-r from-primary-500 to-primary-400 text-black font-bold rounded-xl shadow-lg hover:from-primary-400 hover:to-primary-500 transition-all duration-300"
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
          </svg>
          {t('mortgage.list.createButton')}
        </button>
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
              <div className="flex items-center justify-between">
                <div className="space-y-1">
                  <h3 className="text-lg font-bold text-dark-900 dark:text-white group-hover:text-primary-600 dark:group-hover:text-primary-400 transition-colors">
                    {mortgage.name}
                  </h3>
                  <div className="flex items-center gap-4 text-sm text-light-600 dark:text-gray-400">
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
