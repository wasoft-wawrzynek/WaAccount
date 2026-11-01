import { useTranslation } from 'react-i18next';
import type { AccountItem } from '../../../api/investments/models';
import { IconButton } from '../../../components/ui/IconButton';
import { formatCurrency } from '../helpers';

interface Props {
  accounts: AccountItem[];
  saving: boolean;
  onAddAccount: () => void;
  onEditAccount: (account: AccountItem) => void;
  onArchiveAccount: (account: AccountItem) => void;
  onAddDeposit: (account: AccountItem) => void;
  onAddWithdrawal: (account: AccountItem) => void;
  onAddIncomeCredit: (account: AccountItem) => void;
  onAddMarketValuation: (account: AccountItem) => void;
  onAddTransfer: (account: AccountItem) => void;
}

export function AccountsSection({
  accounts,
  saving,
  onAddAccount,
  onEditAccount,
  onArchiveAccount,
  onAddDeposit,
  onAddWithdrawal,
  onAddIncomeCredit,
  onAddMarketValuation,
  onAddTransfer,
}: Props) {
  const { t } = useTranslation();

  return (
    <section className="rounded-2xl border border-primary-600/20 dark:border-primary-500/20 bg-white/60 dark:bg-dark-800/60 backdrop-blur-sm p-4 sm:p-5 space-y-4">
      <div className="flex items-center justify-between gap-3">
        <h3 className="text-lg font-bold text-dark-900 dark:text-white">{t('investments.edit.accountsTitle')}</h3>
        <IconButton
          variant="primary"
          size="sm"
          onClick={onAddAccount}
          disabled={saving}
          aria-label={t('investments.edit.addAccountButton')}
          title={t('investments.edit.addAccountButton')}
        >
          <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.5} d="M12 4v16m8-8H4" />
          </svg>
        </IconButton>
      </div>

      {accounts.length === 0 ? (
        <p className="text-sm text-light-600 dark:text-gray-400">{t('investments.edit.noAccounts')}</p>
      ) : (
        <div className="grid gap-2">
          {accounts.map((account) => (
            <div
              key={account.id}
              className="flex flex-wrap items-center justify-between gap-3 p-3 rounded-xl border border-primary-600/10 dark:border-primary-500/10"
            >
              <div className="min-w-0">
                <p className="font-semibold text-dark-900 dark:text-white truncate">{account.name}</p>
                <p className="text-xs text-light-600 dark:text-gray-400 truncate">
                  {account.currencyCode} · {t(`investments.accountKind.${account.kind}`)} · {t(`investments.accountLiquidity.${account.liquidity}`)}
                </p>
              </div>
              <div className="flex items-center gap-2">
                <span className="font-bold text-dark-900 dark:text-primary-300 whitespace-nowrap">
                  {formatCurrency(account.balance, account.currencyCode)}
                </span>
                <IconButton
                  variant="default"
                  size="sm"
                  onClick={() => onAddDeposit(account)}
                  disabled={saving}
                  aria-label={t('investments.edit.actions.deposit')}
                  title={t('investments.edit.actions.deposit')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 4v12m0 0l4-4m-4 4l-4-4M5 20h14" />
                  </svg>
                </IconButton>

                <IconButton
                  variant="default"
                  size="sm"
                  onClick={() => onAddWithdrawal(account)}
                  disabled={saving}
                  aria-label={t('investments.edit.actions.withdrawal')}
                  title={t('investments.edit.actions.withdrawal')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M5 4h14m-7 16V8m0 0l4 4m-4-4l-4 4" />
                  </svg>
                </IconButton>

                {account.kind === 'CapitalProtected' ? (
                  <IconButton
                    variant="default"
                    size="sm"
                    onClick={() => onAddIncomeCredit(account)}
                    disabled={saving}
                    aria-label={t('investments.edit.actions.incomeCredit')}
                    title={t('investments.edit.actions.incomeCredit')}
                  >
                    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M12 3l1.8 3.6L18 8.4l-3 2.9.7 4.1L12 13.8l-3.7 1.6.7-4.1-3-2.9 4.2-.8L12 3z" />
                    </svg>
                  </IconButton>
                ) : null}

                {account.kind === 'MarketValued' ? (
                  <IconButton
                    variant="default"
                    size="sm"
                    onClick={() => onAddMarketValuation(account)}
                    disabled={saving}
                    aria-label={t('investments.edit.actions.marketValuation')}
                    title={t('investments.edit.actions.marketValuation')}
                  >
                    <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M4 19h16M6 16l4-4 3 3 5-6" />
                    </svg>
                  </IconButton>
                ) : null}

                <IconButton
                  variant="default"
                  size="sm"
                  onClick={() => onAddTransfer(account)}
                  disabled={saving}
                  aria-label={t('investments.edit.actions.transfer')}
                  title={t('investments.edit.actions.transfer')}
                >
                  <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2.2} d="M7 7h11m0 0l-3-3m3 3l-3 3M17 17H6m0 0l3-3m-3 3l3 3" />
                  </svg>
                </IconButton>

                <button
                  type="button"
                  onClick={() => onEditAccount(account)}
                  className="text-xs font-bold text-primary-700 dark:text-primary-300"
                >
                  {t('common.edit')}
                </button>
                <IconButton
                  variant="danger"
                  size="sm"
                  onClick={() => onArchiveAccount(account)}
                  disabled={saving}
                  aria-label={t('investments.edit.archiveAccountButton')}
                  title={t('investments.edit.archiveAccountButton')}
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
