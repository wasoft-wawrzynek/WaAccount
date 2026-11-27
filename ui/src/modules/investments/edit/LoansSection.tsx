import { useTranslation } from 'react-i18next';
import type { LoanItem } from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { DetailsLink } from '../shared/DetailsLink';
import { formatCurrency } from '../shared/helpers';
import { investmentsPaths } from '../routes';

interface Props {
  loans: LoanItem[];
  saving: boolean;
  onAddLoan: () => void;
  onEditLoan: (loan: LoanItem) => void;
  onDeleteLoan: (loan: LoanItem) => void;
}

export function LoansSection({
  loans,
  saving,
  onAddLoan,
  onEditLoan,
  onDeleteLoan,
}: Props) {
  const { t } = useTranslation();

  return (
    <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
      <div className="flex items-center justify-between gap-3">
        <h3 className="text-lg font-bold text-dark-900 dark:text-white">{t('investments.edit.loansTitle')}</h3>
        <IconButton
          variant="primary"
          size="sm"
          onClick={onAddLoan}
          disabled={saving}
          aria-label={t('investments.edit.addLoanButton')}
          title={t('investments.edit.addLoanButton')}
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
          </svg>
        </IconButton>
      </div>

      {loans.length === 0 ? (
        <p className="text-sm text-light-600 dark:text-gray-400">{t('investments.analysis.noLoans')}</p>
      ) : (
            <div className="divide-y divide-primary-600/10 dark:divide-primary-500/10">
          {loans.map((loan) => (
                <div key={loan.id} className="flex flex-wrap items-center justify-between gap-3 py-3">
              <DetailsLink
                to={investmentsPaths.loanDetails('edit', loan.id)}
                className="group text-left min-w-0 flex-1 rounded-lg px-1 py-1 -mx-1 transition-colors hover:bg-primary-100/40 dark:hover:bg-primary-900/20"
              >
                <div className="flex items-center gap-2 min-w-0">
                  <p className="font-semibold text-dark-900 dark:text-white truncate">{loan.name}</p>
                  <svg className="w-4 h-4 shrink-0 text-light-500 dark:text-gray-500 transition-transform group-hover:translate-x-0.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M9 5l7 7-7 7" />
                  </svg>
                </div>
                <p className="text-xs text-light-600 dark:text-gray-400 truncate">{loan.purpose || '—'}</p>
              </DetailsLink>
              <div className="flex items-center gap-2">
                <span className="font-bold whitespace-nowrap text-dark-900 dark:text-light-300">{formatCurrency(-Math.abs(loan.balance))}</span>
                <IconButton
                  variant="default"
                  size="sm"
                  onClick={() => onEditLoan(loan)}
                  aria-label={t('common.edit')}
                  title={t('common.edit')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16.862 3.487a2.25 2.25 0 113.182 3.182L8.25 18.463 3 21l2.537-5.25L16.862 3.487z" />
                  </svg>
                </IconButton>
                <IconButton
                  variant="danger"
                  size="sm"
                  onClick={() => onDeleteLoan(loan)}
                  disabled={saving}
                  aria-label={t('common.delete')}
                  title={t('common.delete')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16" />
                  </svg>
                </IconButton>
              </div>
            </div>
          ))}
        </div>
      )}
    </section>
  );
}
