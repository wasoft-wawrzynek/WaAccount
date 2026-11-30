import { useTranslation } from 'react-i18next';
import type { DiversificationAccountItem } from '../../../../api/investments/models';
import { formatCurrency } from '../../shared/helpers';

/** Accounts left out of the shares because their value in the main currency is unknown. */
export function UnvaluedAccountsNotice({ accounts }: { accounts: DiversificationAccountItem[] }) {
  const { t } = useTranslation();

  return (
    <section className="rounded-2xl border border-amber-400/40 dark:border-amber-500/40 bg-amber-50/60 dark:bg-amber-950/20 p-4 sm:p-5 space-y-3">
      <div>
        <h4 className="text-sm sm:text-base font-bold text-amber-900 dark:text-amber-200">
          {t('investments.analysis.diversification.unvalued.title')}
        </h4>
        <p className="text-xs text-amber-800 dark:text-amber-300 mt-1">
          {t('investments.analysis.diversification.unvalued.hint')}
        </p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-x-5 gap-y-2.5">
        {accounts.map((account) => (
          <div key={account.id} className="grid grid-cols-[minmax(0,1fr)_auto] gap-3 items-start">
            <div className="min-w-0">
              <p className="text-sm font-semibold text-dark-900 dark:text-dark-100 truncate">{account.name}</p>
              <p className="text-[11px] text-dark-600 dark:text-dark-300">{account.currencyCode}</p>
            </div>
            <p className="text-xs font-semibold text-dark-800 dark:text-dark-100 whitespace-nowrap">
              {formatCurrency(account.balance, account.currencyCode)}
            </p>
          </div>
        ))}
      </div>
    </section>
  );
}
