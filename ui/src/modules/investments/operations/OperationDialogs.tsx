import type { FormEvent, ReactNode } from 'react';
import {
  IconCashBanknoteMinus,
  IconCashBanknotePlus,
  IconCirclePercentage,
  IconCreditCardPay,
  IconCreditCardRefund,
  IconMoneybagEdit,
  IconSwitchHorizontal,
  IconTrendingUp,
} from '@tabler/icons-react';
import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../components/ui/AppButton';
import { AppSelect } from '../../../components/ui/AppSelect';
import { inputClass, compactLabelClass } from '../../../components/ui/formStyles';
import { Modal } from '../../../components/ui/Modal';
import { getLocalDateInputValue } from '../shared/helpers';

type OperationDialogType =
  | 'Deposit'
  | 'Withdrawal'
  | 'Transfer'
  | 'IncomeCredit'
  | 'MarketValuationAdjustment'
  | 'LoanDisbursement'
  | 'LoanRepayment'
  | 'LoanInterestAccrual';

interface AccountOption {
  value: string;
  label: string;
}

interface AccountSelectField {
  accountId: string;
  accountOptions: AccountOption[];
  onAccountIdChange: (value: string) => void;
}

interface CommonDialogProps {
  open: boolean;
  saving: boolean;
  isEditing: boolean;
  error: string;
  date: string;
  notes: string;
  onDateChange: (value: string) => void;
  onNotesChange: (value: string) => void;
  onClose: () => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
}

interface AmountDialogProps extends CommonDialogProps {
  amount: string;
  onAmountChange: (value: string) => void;
}

function formatLabelWithCurrency(label: string, currencyCode?: string): string {
  if (!currencyCode) {
    return label;
  }

  return `${label} (${currencyCode.toUpperCase()})`;
}

function getDialogTitle(
  t: (key: string, options?: Record<string, unknown>) => string,
  isEditing: boolean,
  typeName: OperationDialogType
): ReactNode {
  const typeLabel = t(`investments.types.${typeName}`);
  const titleText = isEditing
    ? t('investments.detail.dialog.editTitle', { type: typeLabel })
    : t('investments.detail.dialog.addTitle', { type: typeLabel });

  return (
    <span className="inline-flex items-center gap-2">
      {renderOperationTypeIcon(typeName, 'h-5 w-5 shrink-0 text-primary-700 dark:text-primary-300')}
      <span>{titleText}</span>
    </span>
  );
}

function renderOperationTypeIcon(typeName: OperationDialogType, className: string): ReactNode {
  switch (typeName) {
    case 'Deposit':
      return <IconCashBanknotePlus className={className} aria-hidden="true" />;
    case 'Withdrawal':
      return <IconCashBanknoteMinus className={className} aria-hidden="true" />;
    case 'Transfer':
      return <IconSwitchHorizontal className={className} aria-hidden="true" />;
    case 'IncomeCredit':
      return <IconCirclePercentage className={className} aria-hidden="true" />;
    case 'MarketValuationAdjustment':
      return <IconTrendingUp className={className} aria-hidden="true" />;
    case 'LoanDisbursement':
      return <IconCreditCardPay className={className} aria-hidden="true" />;
    case 'LoanRepayment':
      return <IconCreditCardRefund className={className} aria-hidden="true" />;
    case 'LoanInterestAccrual':
      return <IconMoneybagEdit className={className} aria-hidden="true" />;
    default:
      return <IconSwitchHorizontal className={className} aria-hidden="true" />;
  }
}

function renderAccountSelect(
  label: string,
  field?: AccountSelectField
) {
  if (!field) {
    return null;
  }

  return (
    <div>
      <label className={compactLabelClass}>{label}</label>
      <AppSelect
        value={field.accountId}
        onChange={field.onAccountIdChange}
        options={field.accountOptions}
      />
    </div>
  );
}

function OperationDialogShell({
  open,
  title,
  saving,
  error,
  date,
  notes,
  onDateChange,
  onNotesChange,
  onClose,
  onSubmit,
  children,
}: CommonDialogProps & { title: ReactNode; children: ReactNode }) {
  const { t } = useTranslation();

  return (
    <Modal open={open} title={title} onClose={onClose}>
      <form onSubmit={onSubmit} className="space-y-4">
        {children}

        <div>
          <label className={compactLabelClass}>{t('investments.edit.dateLabel')}</label>
          <input
            type="date"
            required
            max={getLocalDateInputValue()}
            value={date}
            onChange={(event) => onDateChange(event.target.value)}
            className={inputClass}
          />
        </div>

        <div>
          <label className={compactLabelClass}>{t('investments.edit.notesLabel')}</label>
          <textarea
            value={notes}
            onChange={(event) => onNotesChange(event.target.value)}
            className={`${inputClass} min-h-24 resize-y`}
          />
        </div>

        {error ? (
          <div className="rounded-xl border border-red-400/40 bg-red-500/10 px-4 py-3 text-sm text-red-700 dark:text-red-300">
            {error}
          </div>
        ) : null}

        <div className="flex justify-end gap-2">
          <AppButton variant="secondary" type="button" onClick={onClose} disabled={saving}>
            {t('common.cancel')}
          </AppButton>
          <AppButton variant="primary" type="submit" isLoading={saving} disabled={saving}>
            {t('common.save')}
          </AppButton>
        </div>
      </form>
    </Modal>
  );
}

export function DepositDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  amount,
  destinationAmount,
  destinationAccount,
  showDestinationAmount,
  amountCurrencyCode,
  destinationAmountCurrencyCode,
  onDateChange,
  onNotesChange,
  onAmountChange,
  onDestinationAmountChange,
  onClose,
  onSubmit,
}: AmountDialogProps & {
  destinationAmount: string;
  destinationAccount?: AccountSelectField;
  showDestinationAmount: boolean;
  amountCurrencyCode?: string;
  destinationAmountCurrencyCode?: string;
  onDestinationAmountChange: (value: string) => void;
}) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'Deposit')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.destinationAccountLabel'), destinationAccount)}
      <div>
        <label className={compactLabelClass}>
          {formatLabelWithCurrency(t('investments.edit.amountLabel'), amountCurrencyCode)}
        </label>
        <input
          type="number"
          step="0.01"
          min="0.01"
          value={amount}
          onChange={(event) => onAmountChange(event.target.value)}
          className={inputClass}
        />
      </div>
      {showDestinationAmount ? (
        <div>
          <label className={compactLabelClass}>
            {formatLabelWithCurrency(t('investments.edit.destinationAmountLabel'), destinationAmountCurrencyCode)}
          </label>
          <input
            type="number"
            step="0.01"
            min="0.01"
            value={destinationAmount}
            onChange={(event) => onDestinationAmountChange(event.target.value)}
            className={inputClass}
          />
        </div>
      ) : null}
    </OperationDialogShell>
  );
}

export function WithdrawalDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  amount,
  destinationAmount,
  sourceAccount,
  showDestinationAmount,
  amountCurrencyCode,
  destinationAmountCurrencyCode,
  onDateChange,
  onNotesChange,
  onAmountChange,
  onDestinationAmountChange,
  onClose,
  onSubmit,
}: AmountDialogProps & {
  /** Amount taken from a non-PLN source account, in that account's currency. */
  destinationAmount: string;
  sourceAccount?: AccountSelectField;
  showDestinationAmount: boolean;
  amountCurrencyCode?: string;
  destinationAmountCurrencyCode?: string;
  onDestinationAmountChange: (value: string) => void;
}) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'Withdrawal')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.sourceAccountLabel'), sourceAccount)}
      <div>
        <label className={compactLabelClass}>
          {formatLabelWithCurrency(t('investments.edit.amountLabel'), amountCurrencyCode)}
        </label>
        <input
          type="number"
          step="0.01"
          min="0.01"
          value={amount}
          onChange={(event) => onAmountChange(event.target.value)}
          className={inputClass}
        />
      </div>
      {showDestinationAmount ? (
        <div>
          <label className={compactLabelClass}>
            {formatLabelWithCurrency(t('investments.edit.withdrawnAmountLabel'), destinationAmountCurrencyCode)}
          </label>
          <input
            type="number"
            step="0.01"
            min="0.01"
            value={destinationAmount}
            onChange={(event) => onDestinationAmountChange(event.target.value)}
            className={inputClass}
          />
        </div>
      ) : null}
    </OperationDialogShell>
  );
}

export function IncomeCreditDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  amount,
  destinationAccount,
  onDateChange,
  onNotesChange,
  onAmountChange,
  onClose,
  onSubmit,
}: AmountDialogProps & { destinationAccount?: AccountSelectField }) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'IncomeCredit')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.destinationAccountLabel'), destinationAccount)}
      <div>
        <label className={compactLabelClass}>{t('investments.edit.amountLabel')}</label>
        <input
          type="number"
          step="0.01"
          min="0.01"
          value={amount}
          onChange={(event) => onAmountChange(event.target.value)}
          className={inputClass}
        />
      </div>
    </OperationDialogShell>
  );
}

export function MarketValuationDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  currentAccountValue,
  destinationAccount,
  onDateChange,
  onNotesChange,
  onCurrentAccountValueChange,
  onClose,
  onSubmit,
}: CommonDialogProps & {
  currentAccountValue: string;
  destinationAccount?: AccountSelectField;
  onCurrentAccountValueChange: (value: string) => void;
}) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'MarketValuationAdjustment')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.destinationAccountLabel'), destinationAccount)}
      <div>
        <label className={compactLabelClass}>{t('investments.edit.currentAccountValueLabel')}</label>
        <input
          type="number"
          step="0.01"
          min="0"
          required
          value={currentAccountValue}
          onChange={(event) => onCurrentAccountValueChange(event.target.value)}
          className={inputClass}
        />
      </div>
    </OperationDialogShell>
  );
}

export function TransferDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  amount,
  destinationAmount,
  sourceAccount,
  destinationAccount,
  showDestinationAmount,
  amountCurrencyCode,
  destinationAmountCurrencyCode,
  onDateChange,
  onNotesChange,
  onAmountChange,
  onDestinationAmountChange,
  onClose,
  onSubmit,
}: AmountDialogProps & {
  destinationAmount: string;
  sourceAccount?: AccountSelectField;
  destinationAccount?: AccountSelectField;
  showDestinationAmount: boolean;
  amountCurrencyCode?: string;
  destinationAmountCurrencyCode?: string;
  onDestinationAmountChange: (value: string) => void;
}) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'Transfer')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.sourceAccountLabel'), sourceAccount)}
      {renderAccountSelect(t('investments.edit.destinationAccountLabel'), destinationAccount)}
      <div>
        <label className={compactLabelClass}>
          {formatLabelWithCurrency(t('investments.edit.amountLabel'), amountCurrencyCode)}
        </label>
        <input
          type="number"
          step="0.01"
          min="0.01"
          value={amount}
          onChange={(event) => onAmountChange(event.target.value)}
          className={inputClass}
        />
      </div>
      {showDestinationAmount ? (
        <div>
          <label className={compactLabelClass}>
            {formatLabelWithCurrency(t('investments.edit.destinationAmountLabel'), destinationAmountCurrencyCode)}
          </label>
          <input
            type="number"
            step="0.01"
            min="0.01"
            value={destinationAmount}
            onChange={(event) => onDestinationAmountChange(event.target.value)}
            className={inputClass}
          />
        </div>
      ) : null}
    </OperationDialogShell>
  );
}

export function LoanDisbursementDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  amount,
  destinationAmount,
  showDestinationAmount,
  amountCurrencyCode,
  destinationAmountCurrencyCode,
  sourceAccount,
  destinationAccount,
  onDateChange,
  onNotesChange,
  onAmountChange,
  onDestinationAmountChange,
  onClose,
  onSubmit,
}: AmountDialogProps & {
  destinationAmount: string;
  showDestinationAmount: boolean;
  amountCurrencyCode?: string;
  destinationAmountCurrencyCode?: string;
  sourceAccount?: AccountSelectField;
  destinationAccount?: AccountSelectField;
  onDestinationAmountChange: (value: string) => void;
}) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'LoanDisbursement')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.sourceAccountLabel'), sourceAccount)}
      {renderAccountSelect(t('investments.edit.destinationAccountLabel'), destinationAccount)}
      <div>
        <label className={compactLabelClass}>
          {formatLabelWithCurrency(t('investments.edit.amountLabel'), amountCurrencyCode)}
        </label>
        <input
          type="number"
          step="0.01"
          min="0.01"
          value={amount}
          onChange={(event) => onAmountChange(event.target.value)}
          className={inputClass}
        />
      </div>
      {showDestinationAmount ? (
        <div>
          <label className={compactLabelClass}>
            {formatLabelWithCurrency(t('investments.edit.destinationAmountLabel'), destinationAmountCurrencyCode)}
          </label>
          <input
            type="number"
            step="0.01"
            min="0.01"
            value={destinationAmount}
            onChange={(event) => onDestinationAmountChange(event.target.value)}
            className={inputClass}
          />
        </div>
      ) : null}
    </OperationDialogShell>
  );
}

export function LoanRepaymentDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  amount,
  destinationAmount,
  showDestinationAmount,
  amountCurrencyCode,
  destinationAmountCurrencyCode,
  sourceAccount,
  destinationAccount,
  onDateChange,
  onNotesChange,
  onAmountChange,
  onDestinationAmountChange,
  onClose,
  onSubmit,
}: AmountDialogProps & {
  destinationAmount: string;
  showDestinationAmount: boolean;
  amountCurrencyCode?: string;
  destinationAmountCurrencyCode?: string;
  sourceAccount?: AccountSelectField;
  destinationAccount?: AccountSelectField;
  onDestinationAmountChange: (value: string) => void;
}) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'LoanRepayment')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.sourceAccountLabel'), sourceAccount)}
      {renderAccountSelect(t('investments.edit.destinationAccountLabel'), destinationAccount)}
      <div>
        <label className={compactLabelClass}>
          {formatLabelWithCurrency(t('investments.edit.amountLabel'), amountCurrencyCode)}
        </label>
        <input
          type="number"
          step="0.01"
          min="0.01"
          value={amount}
          onChange={(event) => onAmountChange(event.target.value)}
          className={inputClass}
        />
      </div>
      {showDestinationAmount ? (
        <div>
          <label className={compactLabelClass}>
            {formatLabelWithCurrency(t('investments.edit.destinationAmountLabel'), destinationAmountCurrencyCode)}
          </label>
          <input
            type="number"
            step="0.01"
            min="0.01"
            value={destinationAmount}
            onChange={(event) => onDestinationAmountChange(event.target.value)}
            className={inputClass}
          />
        </div>
      ) : null}
    </OperationDialogShell>
  );
}

export function LoanInterestAccrualDialog({
  open,
  saving,
  isEditing,
  error,
  date,
  notes,
  amount,
  destinationAccount,
  onDateChange,
  onNotesChange,
  onAmountChange,
  onClose,
  onSubmit,
}: AmountDialogProps & {
  destinationAccount?: AccountSelectField;
}) {
  const { t } = useTranslation();

  return (
    <OperationDialogShell
      open={open}
      title={getDialogTitle(t, isEditing, 'LoanInterestAccrual')}
      saving={saving}
      error={error}
      date={date}
      notes={notes}
      onDateChange={onDateChange}
      onNotesChange={onNotesChange}
      onClose={onClose}
      onSubmit={onSubmit}
      isEditing={isEditing}
    >
      {renderAccountSelect(t('investments.edit.destinationAccountLabel'), destinationAccount)}
      <div>
        <label className={compactLabelClass}>{t('investments.edit.amountLabel')}</label>
        <input
          type="number"
          step="0.01"
          min="0.01"
          value={amount}
          onChange={(event) => onAmountChange(event.target.value)}
          className={inputClass}
        />
      </div>
    </OperationDialogShell>
  );
}
