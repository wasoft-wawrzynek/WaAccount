import { useTranslation } from 'react-i18next';
import type { LoanItem } from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { formatCurrency } from '../helpers';

interface Props {
  loans: LoanItem[];
  saving: boolean;
  onAddLoan: () => void;
  onEditLoan: (loan: LoanItem) => void;
  onDeleteLoan: (loan: LoanItem) => void;
  onAddLoanDisbursement: (loan: LoanItem) => void;
  onAddLoanRepayment: (loan: LoanItem) => void;
  onAddLoanInterest: (loan: LoanItem) => void;
}

export function LoansSection({
  loans,
  saving,
  onAddLoan,
  onEditLoan,
  onDeleteLoan,
  onAddLoanDisbursement,
  onAddLoanRepayment,
  onAddLoanInterest,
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
        <div className="grid gap-2">
          {loans.map((loan) => (
            <div key={loan.id} className="flex flex-wrap items-center justify-between gap-3 p-3 rounded-xl border border-primary-600/10 dark:border-primary-500/10">
              <div className="min-w-0">
                <p className="font-semibold text-dark-900 dark:text-white truncate">{loan.name}</p>
                <p className="text-xs text-light-600 dark:text-gray-400 truncate">{loan.purpose || '—'}</p>
              </div>
              <div className="flex items-center gap-2">
                <span className="font-bold text-dark-900 dark:text-primary-300">{formatCurrency(loan.balance)}</span>
                <IconButton
                  variant="default"
                  size="sm"
                  onClick={() => onAddLoanDisbursement(loan)}
                  disabled={saving}
                  aria-label={t('investments.edit.actions.loanDisbursement')}
                  title={t('investments.edit.actions.loanDisbursement')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M4 12h12m0 0l-4-4m4 4l-4 4M20 5v14" />
                  </svg>
                </IconButton>
                <IconButton
                  variant="default"
                  size="sm"
                  onClick={() => onAddLoanRepayment(loan)}
                  disabled={saving}
                  aria-label={t('investments.edit.actions.loanRepayment')}
                  title={t('investments.edit.actions.loanRepayment')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M20 12H8m0 0l4-4m-4 4l4 4M4 5v14" />
                  </svg>
                </IconButton>
                <IconButton
                  variant="default"
                  size="sm"
                  onClick={() => onAddLoanInterest(loan)}
                  disabled={saving}
                  aria-label={t('investments.edit.actions.loanInterestAccrual')}
                  title={t('investments.edit.actions.loanInterestAccrual')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 3v4m0 10v4M4 12h4m8 0h4M6.2 6.2l2.8 2.8m6 6 2.8 2.8m0-12.4-2.8 2.8m-6 6-2.8 2.8" />
                  </svg>
                </IconButton>
                <button type="button" onClick={() => onEditLoan(loan)} className="text-xs font-bold text-primary-700 dark:text-primary-300">{t('common.edit')}</button>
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
