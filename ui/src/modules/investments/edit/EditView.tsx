import { LoadingCard } from '../../../components/LoadingCard';
import { ErrorBanner } from '../../../components/ui/ErrorBanner';
import { AccountModal } from './AccountModal';
import { AccountsSection } from './AccountsSection';
import { LoanModal } from './LoanModal';
import { LoansSection } from './LoansSection';
import { useEditViewController } from './useEditViewController';

export function EditView() {
  const controller = useEditViewController();

  if (controller.loadError) {
    return <ErrorBanner message={controller.loadError.message} onRetry={controller.reload} />;
  }

  if (!controller.loaded) {
    return <LoadingCard />;
  }

  return (
    <div className="space-y-6">
      <ErrorBanner message={controller.actionError} />

      <AccountsSection
        accounts={controller.nonLoanAccounts}
        saving={controller.saving}
        onAddAccount={controller.openAddAccountModal}
        onEditAccount={controller.onEditAccount}
        onArchiveAccount={controller.onArchiveAccount}
      />

      <LoansSection
        loans={controller.loans}
        saving={controller.saving}
        onAddLoan={controller.openAddLoanModal}
        onEditLoan={controller.onEditLoan}
        onDeleteLoan={controller.onDeleteLoan}
      />

      <AccountModal
        open={controller.isAccountModalOpen}
        saving={controller.saving}
        isEditing={controller.isEditingAccount}
        error={controller.accountModalError}
        name={controller.accountName}
        currencyCode={controller.accountCurrencyCode}
        kind={controller.accountKind}
        liquidity={controller.accountLiquidity}
        kindOptions={controller.accountKindOptions}
        liquidityOptions={controller.accountLiquidityOptions}
        setName={controller.setAccountName}
        setCurrencyCode={controller.setAccountCurrencyCode}
        setKind={controller.setAccountKind}
        setLiquidity={controller.setAccountLiquidity}
        onClose={controller.closeAccountModal}
        onSubmit={controller.submitAccount}
      />

      <LoanModal
        open={controller.isLoanModalOpen}
        saving={controller.saving}
        isEditing={controller.isEditingLoan}
        error={controller.loanModalError}
        loanName={controller.loanName}
        loanPurpose={controller.loanPurpose}
        onLoanNameChange={controller.setLoanName}
        onLoanPurposeChange={controller.setLoanPurpose}
        onClose={controller.closeLoanModal}
        onSubmit={controller.submitLoan}
      />
    </div>
  );
}
