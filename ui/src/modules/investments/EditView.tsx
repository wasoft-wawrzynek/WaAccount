import { useTranslation } from 'react-i18next';
import { AccountModal } from './edit/AccountModal';
import { AccountsSection } from './edit/AccountsSection';
import { LoanModal } from './edit/LoanModal';
import { LoansSection } from './edit/LoansSection';
import { OperationModal } from './edit/OperationModal';
import { OperationsSection } from './edit/OperationsSection';
import { useEditViewController } from './edit/useEditViewController';

interface Props {
  onChanged: () => void;
}

export function EditView({ onChanged }: Props) {
  const { t } = useTranslation();
  const controller = useEditViewController({ onChanged });

  if (controller.loading) {
    return <div className="text-sm font-semibold text-light-600 dark:text-gray-300">{t('common.loading')}</div>;
  }

  return (
    <div className="space-y-6">
      {controller.pageError ? (
        <div className="rounded-xl border border-red-400/40 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-300">
          {controller.pageError}
        </div>
      ) : null}

      <AccountsSection
        accounts={controller.nonLoanAccounts}
        saving={controller.saving}
        onAddAccount={controller.openAddAccountModal}
        onEditAccount={controller.onEditAccount}
        onArchiveAccount={controller.onArchiveAccount}
        onAddDeposit={controller.onAddDeposit}
        onAddWithdrawal={controller.onAddWithdrawal}
        onAddIncomeCredit={controller.onAddIncomeCredit}
        onAddMarketValuation={controller.onAddMarketValuation}
        onAddTransfer={controller.onAddTransfer}
      />

      <LoansSection
        loans={controller.loans}
        saving={controller.saving}
        onAddLoan={controller.openAddLoanModal}
        onEditLoan={controller.onEditLoan}
        onDeleteLoan={controller.onDeleteLoan}
        onAddLoanDisbursement={controller.onAddLoanDisbursement}
        onAddLoanRepayment={controller.onAddLoanRepayment}
        onAddLoanInterest={controller.onAddLoanInterest}
      />

      <OperationsSection
        operations={controller.operations}
        saving={controller.saving}
        onEditOperation={controller.onEditOperation}
        onDeleteOperation={controller.onDeleteOperation}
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

      <OperationModal
        open={controller.isOperationModalOpen}
        saving={controller.saving}
        isEditing={controller.isEditingOperation}
        error={controller.operationModalError}
        operationTypeLabel={controller.operationTypeLabel}
        operationAmount={controller.operationAmount}
        destinationAmount={controller.operationDestinationAmount}
        currentAccountValue={controller.operationCurrentAccountValue}
        operationDate={controller.operationDate}
        sourceAccountId={controller.sourceAccountId}
        destinationAccountId={controller.destinationAccountId}
        interestYear={controller.interestYear}
        operationNotes={controller.operationNotes}
        showAmountInput={controller.showAmountInput}
        requiresSourceAccount={controller.requiresSourceAccount}
        requiresDestinationAccount={controller.requiresDestinationAccount}
        requiresDestinationAmount={controller.requiresDestinationAmount}
        requiresCurrentAccountValue={controller.requiresCurrentAccountValue}
        requiresInterestYear={controller.requiresInterestYear}
        sourceAccountOptions={controller.sourceAccountOptions}
        destinationAccountOptions={controller.destinationAccountOptions}
        sourceAccountDisabled={controller.sourceAccountLocked}
        destinationAccountDisabled={controller.destinationAccountLocked}
        onOperationAmountChange={controller.setOperationAmount}
        onDestinationAmountChange={controller.setOperationDestinationAmount}
        onCurrentAccountValueChange={controller.setOperationCurrentAccountValue}
        onOperationDateChange={controller.setOperationDate}
        onSourceAccountIdChange={controller.setSourceAccountId}
        onDestinationAccountIdChange={controller.setDestinationAccountId}
        onInterestYearChange={controller.setInterestYear}
        onOperationNotesChange={controller.setOperationNotes}
        onClose={controller.closeOperationModal}
        onSubmit={controller.submitOperation}
      />
    </div>
  );
}
