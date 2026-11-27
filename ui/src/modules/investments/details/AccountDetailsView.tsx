import { useMemo } from 'react';
import { useTranslation } from 'react-i18next';
import {
  getInvestmentsAccountDetails,
  getInvestmentsAccounts,
} from '../../../api/investments/endpoints';
import { InvestmentAccountKind, type AccountItem } from '../../../api/investments/models';
import { LoadingCard } from '../../../components/LoadingCard';
import { BackIconButton } from '../../../components/ui/BackIconButton';
import { Panel } from '../../../components/ui/Panel';
import { useAsyncData } from '../../../hooks/useAsyncData';
import { DetailsLoadError } from './DetailsLoadError';
import { getAccountKindName, getAccountLiquidityName } from '../shared/enumLabels';
import { formatApproximatePln, formatCurrency } from '../shared/helpers';
import {
  DepositDialog,
  IncomeCreditDialog,
  LoanDisbursementDialog,
  LoanInterestAccrualDialog,
  LoanRepaymentDialog,
  MarketValuationDialog,
  TransferDialog,
  WithdrawalDialog,
} from '../operations/OperationDialogs';
import { OperationsTable } from '../operations/OperationsTable';
import { OperationActionButton } from '../operations/OperationActionButton';
import { OperationKind } from '../operations/operationKinds';
import { useOperationEditor } from '../operations/useOperationEditor';

const NO_ACCOUNTS: AccountItem[] = [];

interface Props {
  canManage: boolean;
  accountId: number;
  onBack: () => void;
}

export function AccountDetailsView({ canManage, accountId, onBack }: Props) {
  const { t } = useTranslation();
  const { data, error, reload } = useAsyncData(
    async () => {
      // Accounts are only needed as operation counterparties, i.e. when operations can be edited.
      const [details, accounts] = await Promise.all([
        getInvestmentsAccountDetails(accountId),
        canManage ? getInvestmentsAccounts() : NO_ACCOUNTS,
      ]);
      return { details, accounts };
    },
    [accountId, canManage]
  );

  const editor = useOperationEditor({
    accounts: data?.accounts ?? NO_ACCOUNTS,
    onCommitted: reload,
  });

  const sourceAccountField = useMemo(
    () => ({
      accountId: editor.sourceAccountId,
      accountOptions: editor.sourceAccountOptions,
      onAccountIdChange: editor.setSourceAccountId,
    }),
    [editor.sourceAccountId, editor.sourceAccountOptions, editor.setSourceAccountId]
  );

  const destinationAccountField = useMemo(
    () => ({
      accountId: editor.destinationAccountId,
      accountOptions: editor.destinationAccountOptions,
      onAccountIdChange: editor.setDestinationAccountId,
    }),
    [editor.destinationAccountId, editor.destinationAccountOptions, editor.setDestinationAccountId]
  );

  if (error) {
    return <DetailsLoadError error={error} onBack={onBack} onRetry={reload} />;
  }

  // Reloads after a save keep the previous data, so only the first load shows this.
  if (!data) {
    return <LoadingCard />;
  }

  const { details } = data;
  const emptyBalanceReason = details.balance <= 0 ? t('investments.edit.insufficientBalance') : undefined;

  return (
    <section className="space-y-4">
      <div className="flex items-center justify-between gap-3 flex-wrap">
        <div className="min-w-0 flex items-start gap-2">
          <BackIconButton onClick={onBack} label={t('investments.detail.backToList')} />
          <div className="min-w-0">
            <h3 className="text-xl font-black text-dark-900 dark:text-white truncate">{details.name}</h3>
            <p className="text-xs text-light-600 dark:text-gray-400">
              {details.currencyCode} · {t(`investments.accountKind.${getAccountKindName(details.kind)}`)} · {t(`investments.accountLiquidity.${getAccountLiquidityName(details.liquidity)}`)}
            </p>
          </div>
        </div>
        <div className="text-right">
          <p className="text-2xl font-black text-dark-900 dark:text-primary-300">
            {formatCurrency(details.balance, details.currencyCode)}
          </p>
          {formatApproximatePln(details.approximateBalancePln) ? (
            <p className="text-xs font-semibold text-light-600 dark:text-gray-400">
              {formatApproximatePln(details.approximateBalancePln)}
            </p>
          ) : null}
        </div>
      </div>

      {canManage ? (
        <div className="flex flex-wrap items-center gap-2">
          <OperationActionButton
            kind={OperationKind.Deposit}
            primary
            onClick={() => editor.openCreateOperation({
              type: OperationKind.Deposit,
              destinationAccountId: details.id,
              lockDestination: true,
            })}
          />
          <OperationActionButton
            kind={OperationKind.Withdrawal}
            disabledReason={emptyBalanceReason}
            onClick={() => editor.openCreateOperation({
              type: OperationKind.Withdrawal,
              sourceAccountId: details.id,
              lockSource: true,
            })}
          />
          <OperationActionButton
            kind={OperationKind.Transfer}
            disabledReason={emptyBalanceReason}
            onClick={() => editor.openCreateOperation({
              type: OperationKind.Transfer,
              sourceAccountId: details.id,
              lockSource: true,
            })}
          />
          {details.kind === InvestmentAccountKind.CapitalProtected ? (
            <OperationActionButton
              kind={OperationKind.IncomeCredit}
              onClick={() => editor.openCreateOperation({
                type: OperationKind.IncomeCredit,
                destinationAccountId: details.id,
                lockDestination: true,
              })}
            />
          ) : null}
          {details.kind === InvestmentAccountKind.MarketValued ? (
            <OperationActionButton
              kind={OperationKind.MarketValuationAdjustment}
              onClick={() => editor.openCreateOperation({
                type: OperationKind.MarketValuationAdjustment,
                destinationAccountId: details.id,
                lockDestination: true,
              })}
            />
          ) : null}
        </div>
      ) : null}

      <Panel title={t('investments.detail.operationsTitle')}>
        <OperationsTable
          operations={details.operations}
          canManage={canManage}
          busy={editor.saving}
          onEditOperation={editor.openEditOperation}
          onDeleteOperation={editor.deleteOperation}
        />
      </Panel>

      <DepositDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.Deposit}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        amount={editor.operationAmount}
        destinationAmount={editor.operationDestinationAmount}
        date={editor.operationDate}
        notes={editor.operationNotes}
        destinationAccount={editor.destinationAccountLocked ? undefined : destinationAccountField}
        showDestinationAmount={editor.requiresDestinationAmount}
        amountCurrencyCode={editor.depositAmountCurrencyCode}
        destinationAmountCurrencyCode={editor.selectedDestinationAccountCurrencyCode}
        onAmountChange={editor.setOperationAmount}
        onDestinationAmountChange={editor.setOperationDestinationAmount}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />

      <WithdrawalDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.Withdrawal}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        amount={editor.operationAmount}
        destinationAmount={editor.operationDestinationAmount}
        date={editor.operationDate}
        notes={editor.operationNotes}
        sourceAccount={editor.sourceAccountLocked ? undefined : sourceAccountField}
        showDestinationAmount={editor.requiresDestinationAmount}
        amountCurrencyCode={editor.withdrawalAmountCurrencyCode}
        destinationAmountCurrencyCode={editor.selectedSourceAccountCurrencyCode}
        onAmountChange={editor.setOperationAmount}
        onDestinationAmountChange={editor.setOperationDestinationAmount}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />

      <IncomeCreditDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.IncomeCredit}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        amount={editor.operationAmount}
        date={editor.operationDate}
        notes={editor.operationNotes}
        destinationAccount={editor.destinationAccountLocked ? undefined : destinationAccountField}
        onAmountChange={editor.setOperationAmount}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />

      <MarketValuationDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.MarketValuationAdjustment}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        currentAccountValue={editor.operationCurrentAccountValue}
        date={editor.operationDate}
        notes={editor.operationNotes}
        destinationAccount={editor.destinationAccountLocked ? undefined : destinationAccountField}
        onCurrentAccountValueChange={editor.setOperationCurrentAccountValue}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />

      <TransferDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.Transfer}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        amount={editor.operationAmount}
        destinationAmount={editor.operationDestinationAmount}
        date={editor.operationDate}
        notes={editor.operationNotes}
        sourceAccount={editor.sourceAccountLocked ? undefined : sourceAccountField}
        destinationAccount={editor.destinationAccountLocked ? undefined : destinationAccountField}
        showDestinationAmount={editor.requiresDestinationAmount}
        amountCurrencyCode={editor.selectedSourceAccountCurrencyCode}
        destinationAmountCurrencyCode={editor.selectedDestinationAccountCurrencyCode}
        onAmountChange={editor.setOperationAmount}
        onDestinationAmountChange={editor.setOperationDestinationAmount}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />

      <LoanDisbursementDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.LoanDisbursement}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        amount={editor.operationAmount}
        destinationAmount={editor.operationDestinationAmount}
        date={editor.operationDate}
        notes={editor.operationNotes}
        sourceAccount={editor.sourceAccountLocked ? undefined : sourceAccountField}
        destinationAccount={editor.destinationAccountLocked ? undefined : destinationAccountField}
        showDestinationAmount={editor.requiresDestinationAmount}
        amountCurrencyCode={editor.selectedSourceAccountCurrencyCode}
        destinationAmountCurrencyCode={editor.selectedDestinationAccountCurrencyCode}
        onAmountChange={editor.setOperationAmount}
        onDestinationAmountChange={editor.setOperationDestinationAmount}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />

      <LoanRepaymentDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.LoanRepayment}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        amount={editor.operationAmount}
        destinationAmount={editor.operationDestinationAmount}
        date={editor.operationDate}
        notes={editor.operationNotes}
        sourceAccount={editor.sourceAccountLocked ? undefined : sourceAccountField}
        destinationAccount={editor.destinationAccountLocked ? undefined : destinationAccountField}
        showDestinationAmount={editor.requiresDestinationAmount}
        amountCurrencyCode={editor.selectedSourceAccountCurrencyCode}
        destinationAmountCurrencyCode={editor.selectedDestinationAccountCurrencyCode}
        onAmountChange={editor.setOperationAmount}
        onDestinationAmountChange={editor.setOperationDestinationAmount}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />

      <LoanInterestAccrualDialog
        open={editor.isOperationModalOpen && editor.operationType === OperationKind.LoanInterestAccrual}
        saving={editor.saving}
        isEditing={editor.isEditingOperation}
        error={editor.operationModalError}
        amount={editor.operationAmount}
        date={editor.operationDate}
        notes={editor.operationNotes}
        destinationAccount={editor.destinationAccountLocked ? undefined : destinationAccountField}
        onAmountChange={editor.setOperationAmount}
        onDateChange={editor.setOperationDate}
        onNotesChange={editor.setOperationNotes}
        onClose={editor.closeOperationModal}
        onSubmit={editor.submitOperation}
      />
    </section>
  );
}
