import { useTranslation } from 'react-i18next';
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

      <LoansSection
        loans={controller.loans}
        saving={controller.saving}
        onAddLoan={controller.openAddLoanModal}
        onEditLoan={controller.onEditLoan}
        onDeleteLoan={controller.onDeleteLoan}
      />

      <OperationsSection
        operations={controller.operations}
        saving={controller.saving}
        onAddOperation={controller.openAddOperationModal}
        onEditOperation={controller.onEditOperation}
        onDeleteOperation={controller.onDeleteOperation}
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
        operationType={controller.operationType}
        operationAmount={controller.operationAmount}
        operationDate={controller.operationDate}
        selectedLoanId={controller.selectedLoanId}
        interestYear={controller.interestYear}
        operationNotes={controller.operationNotes}
        requiresLoan={controller.requiresLoan}
        requiresInterestYear={controller.requiresInterestYear}
        operationTypeOptions={controller.operationTypeOptions}
        loanOptions={controller.loanOptions}
        onOperationTypeChange={controller.setOperationType}
        onOperationAmountChange={controller.setOperationAmount}
        onOperationDateChange={controller.setOperationDate}
        onSelectedLoanIdChange={controller.setSelectedLoanId}
        onInterestYearChange={controller.setInterestYear}
        onOperationNotesChange={controller.setOperationNotes}
        onClose={controller.closeOperationModal}
        onSubmit={controller.submitOperation}
      />
    </div>
  );
}
