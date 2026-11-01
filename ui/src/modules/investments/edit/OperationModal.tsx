import type { FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../components/ui/AppButton';
import { AppSelect } from '../../../components/ui/AppSelect';
import { inputClass, labelClass } from './formStyles';
import { ModalShell } from './ModalShell';

interface AccountOption {
  value: string;
  label: string;
}

interface Props {
  open: boolean;
  saving: boolean;
  isEditing: boolean;
  error: string;
  operationTypeLabel: string;
  operationAmount: string;
  destinationAmount: string;
  currentAccountValue: string;
  operationDate: string;
  sourceAccountId: string;
  destinationAccountId: string;
  interestYear: string;
  operationNotes: string;
  showAmountInput: boolean;
  requiresSourceAccount: boolean;
  requiresDestinationAccount: boolean;
  requiresDestinationAmount: boolean;
  requiresCurrentAccountValue: boolean;
  requiresInterestYear: boolean;
  sourceAccountOptions: AccountOption[];
  destinationAccountOptions: AccountOption[];
  sourceAccountDisabled: boolean;
  destinationAccountDisabled: boolean;
  onOperationAmountChange: (value: string) => void;
  onDestinationAmountChange: (value: string) => void;
  onCurrentAccountValueChange: (value: string) => void;
  onOperationDateChange: (value: string) => void;
  onSourceAccountIdChange: (value: string) => void;
  onDestinationAccountIdChange: (value: string) => void;
  onInterestYearChange: (value: string) => void;
  onOperationNotesChange: (value: string) => void;
  onClose: () => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
}

export function OperationModal({
  open,
  saving,
  isEditing,
  error,
  operationTypeLabel,
  operationAmount,
  destinationAmount,
  currentAccountValue,
  operationDate,
  sourceAccountId,
  destinationAccountId,
  interestYear,
  operationNotes,
  showAmountInput,
  requiresSourceAccount,
  requiresDestinationAccount,
  requiresDestinationAmount,
  requiresCurrentAccountValue,
  requiresInterestYear,
  sourceAccountOptions,
  destinationAccountOptions,
  sourceAccountDisabled,
  destinationAccountDisabled,
  onOperationAmountChange,
  onDestinationAmountChange,
  onCurrentAccountValueChange,
  onOperationDateChange,
  onSourceAccountIdChange,
  onDestinationAccountIdChange,
  onInterestYearChange,
  onOperationNotesChange,
  onClose,
  onSubmit,
}: Props) {
  const { t } = useTranslation();

  return (
    <ModalShell
      open={open}
      title={isEditing ? t('investments.edit.editOperationTitle') : t('investments.edit.addOperationTitle')}
      onClose={onClose}
    >
      <form onSubmit={onSubmit} className="space-y-4">
        <div>
          <label className={labelClass}>{t('investments.edit.typeLabel')}</label>
          <div className="px-4 py-2 border-2 border-light-300 dark:border-dark-600 rounded-xl bg-light-100/50 dark:bg-black/40 text-dark-900 dark:text-white font-semibold">
            {operationTypeLabel}
          </div>
        </div>

        {showAmountInput ? (
          <div>
            <label className={labelClass}>{t('investments.edit.amountLabel')}</label>
            <input
              type="number"
              step="0.01"
              min="0.01"
              value={operationAmount}
              onChange={(event) => onOperationAmountChange(event.target.value)}
              className={inputClass}
            />
          </div>
        ) : null}

        {requiresCurrentAccountValue ? (
          <div>
            <label className={labelClass}>{t('investments.edit.currentAccountValueLabel')}</label>
            <input
              type="number"
              step="0.01"
              min="0"
              value={currentAccountValue}
              onChange={(event) => onCurrentAccountValueChange(event.target.value)}
              className={inputClass}
            />
          </div>
        ) : null}

        <div>
          <label className={labelClass}>{t('investments.edit.dateLabel')}</label>
          <input
            type="date"
            value={operationDate}
            onChange={(event) => onOperationDateChange(event.target.value)}
            className={inputClass}
          />
        </div>

        {requiresSourceAccount ? (
          <div>
            <label className={labelClass}>{t('investments.edit.sourceAccountLabel')}</label>
            <AppSelect
              value={sourceAccountId}
              onChange={onSourceAccountIdChange}
              options={sourceAccountOptions}
              disabled={sourceAccountDisabled}
            />
          </div>
        ) : null}

        {requiresDestinationAccount ? (
          <div>
            <label className={labelClass}>{t('investments.edit.destinationAccountLabel')}</label>
            <AppSelect
              value={destinationAccountId}
              onChange={onDestinationAccountIdChange}
              options={destinationAccountOptions}
              disabled={destinationAccountDisabled}
            />
          </div>
        ) : null}

        {requiresDestinationAmount ? (
          <div>
            <label className={labelClass}>{t('investments.edit.destinationAmountLabel')}</label>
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

        {requiresInterestYear ? (
          <div>
            <label className={labelClass}>{t('investments.edit.interestYearLabel')}</label>
            <input
              type="number"
              min="2000"
              max="2100"
              value={interestYear}
              onChange={(event) => onInterestYearChange(event.target.value)}
              className={inputClass}
            />
          </div>
        ) : null}

        <div>
          <label className={labelClass}>{t('investments.edit.notesLabel')}</label>
          <textarea
            value={operationNotes}
            onChange={(event) => onOperationNotesChange(event.target.value)}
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
            {isEditing ? t('common.save') : t('common.add')}
          </AppButton>
        </div>
      </form>
    </ModalShell>
  );
}
