import { useTranslation } from 'react-i18next';
import type { MortgageListItem } from '../../api/mortgage/models';

interface Props {
  mortgage: MortgageListItem;
  onBack: () => void;
  onRateChanges: () => void;
  onOverpayments: () => void;
  onDisbursements: () => void;
}

const formatCurrency = (value: number): string =>
  new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' }).format(value);

export function MortgageDetailView({ mortgage, onBack, onRateChanges, onOverpayments, onDisbursements }: Props) {
  const { t } = useTranslation();

  const navItems = [
    {
      label: t('mortgage.detail.rateChanges'),
      onClick: onRateChanges,
      icon: (
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z" />
      ),
    },
    {
      label: t('mortgage.detail.overpayments'),
      onClick: onOverpayments,
      icon: (
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 6v6m0 0v6m0-6h6m-6 0H6" />
      ),
    },
    {
      label: t('mortgage.detail.disbursements'),
      onClick: onDisbursements,
      icon: (
        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4" />
      ),
    },
  ];

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button
          type="button"
          onClick={onBack}
          className="w-10 h-10 rounded-xl bg-white/40 dark:bg-dark-800/50 border border-primary-600/30 dark:border-primary-500/20 hover:border-primary-600/60 dark:hover:border-primary-500/40 flex items-center justify-center transition-all duration-300"
        >
          <svg className="w-4 h-4 text-dark-700 dark:text-gray-300" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M15 19l-7-7 7-7" />
          </svg>
        </button>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-primary-400">{mortgage.name}</h2>
          <p className="text-sm text-light-600 dark:text-gray-400 mt-0.5">
            {t('mortgage.list.installments', { count: mortgage.totalInstallments })}
            {' · '}
            {formatCurrency(mortgage.totalLoanAmount)}
          </p>
        </div>
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        {navItems.map((item) => (
          <button
            key={item.label}
            type="button"
            onClick={item.onClick}
            className="flex items-center gap-4 p-5 bg-white/50 dark:bg-dark-800/50 backdrop-blur-sm border-2 border-primary-600/20 dark:border-primary-500/20 rounded-2xl hover:border-primary-600/50 dark:hover:border-primary-500/50 hover:shadow-lg transition-all duration-300 group text-left"
          >
            <div className="w-10 h-10 flex-shrink-0 rounded-xl bg-primary-600/10 dark:bg-primary-500/10 flex items-center justify-center group-hover:bg-primary-600/20 dark:group-hover:bg-primary-500/20 transition-colors">
              <svg className="w-5 h-5 text-primary-600 dark:text-primary-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                {item.icon}
              </svg>
            </div>
            <span className="font-bold text-dark-900 dark:text-white group-hover:text-primary-600 dark:group-hover:text-primary-400 transition-colors">
              {item.label}
            </span>
            <svg className="w-4 h-4 text-primary-500 ml-auto opacity-0 group-hover:opacity-100 transition-opacity flex-shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 5l7 7-7 7" />
            </svg>
          </button>
        ))}
      </div>
    </div>
  );
}
