import { useState } from 'react';
import { IconArchive, IconTrash } from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import {
  archiveInvestmentsAccount,
  deleteInvestmentsLoan,
  getInvestmentsAccounts,
  getInvestmentsLoans,
} from '../../../api/investments/endpoints';
import { InvestmentAccountKind, type AccountItem, type LoanItem } from '../../../api/investments/models';
import { LoadingCard } from '../../../components/LoadingCard';
import { ErrorBanner } from '../../../components/ui/ErrorBanner';
import { useAsyncData } from '../../../hooks/useAsyncData';
import { useConfirmedAction } from '../../../hooks/useConfirmedAction';
import { investmentsPaths } from '../routes';
import { getAccountKindName, getAccountLiquidityName } from '../shared/enumLabels';
import { formatApproximatePln, formatCurrency } from '../shared/helpers';
import { AccountFormModal } from './AccountFormModal';
import { EditableListRow, EditableListSection } from './EditableList';
import { LoanFormModal } from './LoanFormModal';

async function loadAccountsAndLoans() {
  const [accounts, loans] = await Promise.all([getInvestmentsAccounts(), getInvestmentsLoans()]);
  // Loans are listed through their own endpoint; their backing accounts are not shown as accounts.
  return { accounts: accounts.filter((account) => account.kind !== InvestmentAccountKind.Loan), loans };
}

/** `null`: closed, `'new'`: adding, an item: editing it. */
type FormTarget<T> = T | 'new' | null;

export function EditView() {
  const { t } = useTranslation();
  const { data, error, reload } = useAsyncData(loadAccountsAndLoans, []);
  const listAction = useConfirmedAction(reload);
  const [accountForm, setAccountForm] = useState<FormTarget<AccountItem>>(null);
  const [loanForm, setLoanForm] = useState<FormTarget<LoanItem>>(null);

  if (error) {
    return <ErrorBanner message={error.message} onRetry={reload} />;
  }

  if (!data) {
    return <LoadingCard />;
  }


  return (
    <div className="space-y-6">
      <ErrorBanner message={listAction.error} />

      <EditableListSection
        title={t('investments.edit.accountsTitle')}
        addLabel={t('investments.edit.addAccountButton')}
        emptyText={t('investments.edit.noAccounts')}
        isEmpty={data.accounts.length === 0}
        busy={listAction.busy}
        onAdd={() => setAccountForm('new')}
      >
        {data.accounts.map((account) => (
          <EditableListRow
            key={account.id}
            detailsPath={investmentsPaths.accountDetails('edit', account.id)}
            title={account.name}
            subtitle={[
              account.currencyCode,
              t(`investments.accountKind.${getAccountKindName(account.kind)}`),
              t(`investments.accountLiquidity.${getAccountLiquidityName(account.liquidity)}`),
            ].join(' · ')}
            amount={formatCurrency(account.balance, account.currencyCode)}
            amountHint={formatApproximatePln(account.approximateBalancePln)}
            removeLabel={t('investments.edit.archiveAccountButton')}
            removeIcon={IconArchive}
            busy={listAction.busy}
            onEdit={() => setAccountForm(account)}
            onRemove={() => listAction.run(
              t('investments.edit.confirmArchiveAccount', { name: account.name }),
              () => archiveInvestmentsAccount(account.id)
            )}
          />
        ))}
      </EditableListSection>

      <EditableListSection
        title={t('investments.edit.loansTitle')}
        addLabel={t('investments.edit.addLoanButton')}
        emptyText={t('investments.analysis.noLoans')}
        isEmpty={data.loans.length === 0}
        busy={listAction.busy}
        onAdd={() => setLoanForm('new')}
      >
        {data.loans.map((loan) => (
          <EditableListRow
            key={loan.id}
            detailsPath={investmentsPaths.loanDetails('edit', loan.id)}
            title={loan.name}
            subtitle={loan.purpose || '—'}
            amount={formatCurrency(-Math.abs(loan.balance))}
            removeLabel={t('common.delete')}
            removeIcon={IconTrash}
            busy={listAction.busy}
            onEdit={() => setLoanForm(loan)}
            onRemove={() => listAction.run(
              t('investments.edit.confirmDeleteLoan', { name: loan.name }),
              () => deleteInvestmentsLoan(loan.id)
            )}
          />
        ))}
      </EditableListSection>

      {accountForm ? (
        <AccountFormModal
          account={accountForm === 'new' ? undefined : accountForm}
          onClose={() => setAccountForm(null)}
          onSaved={() => {
            setAccountForm(null);
            void reload();
          }}
        />
      ) : null}

      {loanForm ? (
        <LoanFormModal
          loan={loanForm === 'new' ? undefined : loanForm}
          onClose={() => setLoanForm(null)}
          onSaved={() => {
            setLoanForm(null);
            void reload();
          }}
        />
      ) : null}
    </div>
  );
}
