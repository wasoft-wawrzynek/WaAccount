import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import { getInvestmentsAccounts } from '../../../api/investments/endpoints';
import type { AccountItem } from '../../../api/investments/models';
import { AppButton } from '../../../components/ui/AppButton';
import { AppSelect } from '../../../components/ui/AppSelect';
import { ErrorBanner } from '../../../components/ui/ErrorBanner';
import { compactLabelClass, inputClass } from '../../../components/ui/formStyles';
import { Modal } from '../../../components/ui/Modal';
import { useAsyncData } from '../../../hooks/useAsyncData';
import { getLocalDateInputValue } from '../shared/helpers';
import {
  getAccountOptions,
  getOperationFormRules,
  validateOperationDraft,
  type AccountSide,
  type OperationDraft,
} from './operationForm';
import { OPERATION_KINDS } from './operationKinds';
import { saveOperation } from './saveOperation';

const NO_ACCOUNTS: AccountItem[] = [];

interface Props {
  initialDraft: OperationDraft;
  onClose: () => void;
  /** Called after the operation was stored; the dialog is expected to be unmounted. */
  onSaved: () => void;
}

/** Create/edit dialog for every operation kind. Mount it only while it is open. */
export function OperationDialog({ initialDraft, onClose, onSaved }: Props) {
  const { t } = useTranslation();
  const fieldId = useId();
  const accountsQuery = useAsyncData(getInvestmentsAccounts, []);
  const accounts = accountsQuery.data ?? NO_ACCOUNTS;
  const [draft, setDraft] = useState(initialDraft);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const rules = getOperationFormRules(draft, accounts);
  const isEditing = draft.operationId !== null;
  const update = (changes: Partial<OperationDraft>) => setDraft((current) => ({ ...current, ...changes }));

  const close = () => {
    if (!saving) {
      onClose();
    }
  };

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    const result = validateOperationDraft(draft, rules);
    if (!result.ok) {
      setError(t(result.errorKey));
      return;
    }

    try {
      setSaving(true);
      setError('');
      await saveOperation(draft.kind, draft.operationId, result.values);
      onSaved();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
      setSaving(false);
    }
  };

  const TitleIcon = OPERATION_KINDS[draft.kind].icon;
  const typeLabel = t(`investments.types.${draft.kind}`);
  const title = (
    <span className="inline-flex items-center gap-2">
      <TitleIcon className="h-5 w-5 shrink-0 text-primary-700 dark:text-primary-300" aria-hidden="true" />
      <span>{t(isEditing ? 'investments.detail.dialog.editTitle' : 'investments.detail.dialog.addTitle', { type: typeLabel })}</span>
    </span>
  );

  const renderAccountSelect = (side: AccountSide) => {
    const id = `${fieldId}-${side}`;
    const accountId = side === 'source' ? draft.sourceAccountId : draft.destinationAccountId;

    return (
      <div>
        <label htmlFor={id} className={compactLabelClass}>
          {t(side === 'source' ? 'investments.edit.sourceAccountLabel' : 'investments.edit.destinationAccountLabel')}
        </label>
        <AppSelect
          id={id}
          value={accountId ?? ''}
          onChange={(value) => update(side === 'source'
            ? { sourceAccountId: Number(value) }
            : { destinationAccountId: Number(value) })}
          options={getAccountOptions(draft, side, accounts).map((account) => ({
            value: account.id,
            label: `${account.name} (${account.currencyCode})`,
          }))}
          disabled={!accountsQuery.data}
        />
      </div>
    );
  };

  return (
    <Modal open title={title} onClose={close}>
      <form onSubmit={submit} className="space-y-4">
        <ErrorBanner message={accountsQuery.error?.message} onRetry={accountsQuery.reload} />

        {rules.usesSourceAccount && draft.lockedSide !== 'source' ? renderAccountSelect('source') : null}
        {rules.usesDestinationAccount && draft.lockedSide !== 'destination' ? renderAccountSelect('destination') : null}

        {rules.valueField === 'amount' ? (
          <AmountInput
            id={`${fieldId}-amount`}
            label={withCurrency(t('investments.edit.amountLabel'), rules.amountCurrency)}
            value={draft.amount}
            onChange={(amount) => update({ amount })}
          />
        ) : (
          <AmountInput
            id={`${fieldId}-value`}
            label={withCurrency(t('investments.edit.currentAccountValueLabel'), rules.amountCurrency)}
            value={draft.currentAccountValue}
            onChange={(currentAccountValue) => update({ currentAccountValue })}
            allowZero
          />
        )}

        {rules.convertedAmount ? (
          <AmountInput
            id={`${fieldId}-converted`}
            label={withCurrency(t(rules.convertedAmount.labelKey), rules.convertedAmount.currency)}
            value={draft.destinationAmount}
            onChange={(destinationAmount) => update({ destinationAmount })}
          />
        ) : null}

        <div>
          <label htmlFor={`${fieldId}-date`} className={compactLabelClass}>{t('investments.edit.dateLabel')}</label>
          <input
            id={`${fieldId}-date`}
            type="date"
            required
            max={getLocalDateInputValue()}
            value={draft.date}
            onChange={(event) => update({ date: event.target.value })}
            className={inputClass}
          />
        </div>

        <div>
          <label htmlFor={`${fieldId}-notes`} className={compactLabelClass}>{t('investments.edit.notesLabel')}</label>
          <textarea
            id={`${fieldId}-notes`}
            value={draft.notes}
            onChange={(event) => update({ notes: event.target.value })}
            className={`${inputClass} min-h-24 resize-y`}
          />
        </div>

        <ErrorBanner message={error} />

        <div className="flex justify-end gap-2">
          <AppButton variant="secondary" type="button" onClick={close} disabled={saving}>
            {t('common.cancel')}
          </AppButton>
          {/* Saving needs the accounts: they decide whether a converted amount is required. */}
          <AppButton variant="primary" type="submit" isLoading={saving} disabled={saving || !accountsQuery.data}>
            {t('common.save')}
          </AppButton>
        </div>
      </form>
    </Modal>
  );
}

interface AmountInputProps {
  id: string;
  label: string;
  value: string;
  onChange: (value: string) => void;
  allowZero?: boolean;
}

function AmountInput({ id, label, value, onChange, allowZero = false }: AmountInputProps) {
  return (
    <div>
      <label htmlFor={id} className={compactLabelClass}>{label}</label>
      <input
        id={id}
        type="number"
        step="0.01"
        min={allowZero ? '0' : '0.01'}
        value={value}
        onChange={(event) => onChange(event.target.value)}
        className={inputClass}
      />
    </div>
  );
}

function withCurrency(label: string, currencyCode: string | undefined): string {
  return currencyCode ? `${label} (${currencyCode})` : label;
}
