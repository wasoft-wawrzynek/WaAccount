import { useMemo } from 'react';
import {
  IconCashBanknoteMinus,
  IconCashBanknotePlus,
  IconCirclePercentage,
  IconSwitchHorizontal,
  IconTrendingUp,
} from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import {
  getInvestmentsAccountDetails,
  getInvestmentsAccounts,
} from '../../../api/investments/endpoints';
import { InvestmentAccountKind, type AccountItem } from '../../../api/investments/models';
import { LoadingCard } from '../../../components/LoadingCard';
import { AppButton } from '../../../components/ui/AppButton';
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
import { OperationEditorType, useOperationEditor } from '../operations/useOperationEditor';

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
          <AppButton
            variant="primary"
            onClick={() => editor.openCreateOperation({
              type: OperationEditorType.Deposit,
              destinationAccountId: details.id,
              lockDestination: true,
            })}
            aria-label={t('investments.edit.actions.deposit')}
            title={t('investments.edit.actions.deposit')}
          >
            <IconCashBanknotePlus className="h-5 w-5 shrink-0" aria-hidden="true" />
            <span className="hidden sm:inline">{t('investments.typesShort.Deposit')}</span>
            <span className="sr-only sm:hidden">{t('investments.types.Deposit')}</span>
          </AppButton>
          <AppButton
            variant="secondary"
            disabled={details.balance <= 0}
            onClick={() => editor.openCreateOperation({
              type: OperationEditorType.Withdrawal,
              sourceAccountId: details.id,
              lockSource: true,
            })}
            aria-label={t('investments.edit.actions.withdrawal')}
            title={details.balance <= 0 ? t('investments.edit.insufficientBalance') : t('investments.edit.actions.withdrawal')}
          >
            <IconCashBanknoteMinus className="h-5 w-5 shrink-0" aria-hidden="true" />
            <span className="hidden sm:inline">{t('investments.typesShort.Withdrawal')}</span>
            <span className="sr-only sm:hidden">{t('investments.types.Withdrawal')}</span>
          </AppButton>
          <AppButton
            variant="secondary"
            disabled={details.balance <= 0}
            onClick={() => editor.openCreateOperation({
              type: OperationEditorType.Transfer,
              sourceAccountId: details.id,
              lockSource: true,
            })}
            aria-label={t('investments.edit.actions.transfer')}
            title={details.balance <= 0 ? t('investments.edit.insufficientBalance') : t('investments.edit.actions.transfer')}
          >
            <IconSwitchHorizontal className="h-5 w-5 shrink-0" aria-hidden="true" />
            <span className="hidden sm:inline">{t('investments.typesShort.Transfer')}</span>
            <span className="sr-only sm:hidden">{t('investments.types.Transfer')}</span>
          </AppButton>
          {details.kind === InvestmentAccountKind.CapitalProtected ? (
            <AppButton
              variant="secondary"
              onClick={() => editor.openCreateOperation({
                type: OperationEditorType.IncomeCredit,
                destinationAccountId: details.id,
                lockDestination: true,
              })}
              aria-label={t('investments.edit.actions.incomeCredit')}
              title={t('investments.edit.actions.incomeCredit')}
            >
              <IconCirclePercentage className="h-5 w-5 shrink-0" aria-hidden="true" />
              <span className="hidden sm:inline">{t('investments.typesShort.IncomeCredit')}</span>
              <span className="sr-only sm:hidden">{t('investments.types.IncomeCredit')}</span>
            </AppButton>
          ) : null}
          {details.kind === InvestmentAccountKind.MarketValued ? (
            <AppButton
              variant="secondary"
              onClick={() => editor.openCreateOperation({
                type: OperationEditorType.MarketValuationAdjustment,
                destinationAccountId: details.id,
                lockDestination: true,
              })}
              aria-label={t('investments.edit.actions.marketValuation')}
              title={t('investments.edit.actions.marketValuation')}
            >
              <IconTrendingUp className="h-5 w-5 shrink-0" aria-hidden="true" />
              <span className="hidden sm:inline">{t('investments.typesShort.MarketValuationAdjustment')}</span>
              <span className="sr-only sm:hidden">{t('investments.types.MarketValuationAdjustment')}</span>
            </AppButton>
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.Deposit}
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.Withdrawal}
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.IncomeCredit}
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.MarketValuationAdjustment}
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.Transfer}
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.LoanDisbursement}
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.LoanRepayment}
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
        open={editor.isOperationModalOpen && editor.operationType === OperationEditorType.LoanInterestAccrual}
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
