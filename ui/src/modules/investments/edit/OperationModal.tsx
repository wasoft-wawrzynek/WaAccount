import type { FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { InvestmentOperationType } from '../../../api/investments/models';
import { AppButton } from '../../../components/ui/AppButton';
import { AppSelect } from '../../../components/ui/AppSelect';
import { inputClass, labelClass } from './formStyles';
import { ModalShell } from './ModalShell';

interface OperationTypeOption {
  value: InvestmentOperationType;
  label: string;
}

interface AccountOption {
  value: string;
  label: string;
}

interface Props {
  open: boolean;
  saving: boolean;
  isEditing: boolean;
  error: string;
  operationType: InvestmentOperationType;
  operationAmount: string;
  operationDate: string;
  sourceAccountId: string;
  destinationAccountId: string;
  interestYear: string;
  operationNotes: string;
  requiresSourceAccount: boolean;
  requiresDestinationAccount: boolean;
  requiresInterestYear: boolean;
  operationTypeOptions: OperationTypeOption[];
  sourceAccountOptions: AccountOption[];
  destinationAccountOptions: AccountOption[];
  onOperationTypeChange: (value: InvestmentOperationType) => void;
  onOperationAmountChange: (value: string) => void;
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
  operationType,
  operationAmount,
  operationDate,
  sourceAccountId,
  destinationAccountId,
  interestYear,
  operationNotes,
  requiresSourceAccount,
  requiresDestinationAccount,
  requiresInterestYear,
  operationTypeOptions,
  sourceAccountOptions,
  destinationAccountOptions,
  onOperationTypeChange,
  onOperationAmountChange,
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
          <AppSelect
            value={operationType}
            onChange={(value) => onOperationTypeChange(value as InvestmentOperationType)}
            options={operationTypeOptions}
          />
        </div>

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
