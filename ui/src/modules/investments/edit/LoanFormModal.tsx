import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import type { ApiError } from '../../../api';
import { createInvestmentsLoan, updateInvestmentsLoan } from '../../../api/investments/endpoints';
import type { LoanItem } from '../../../api/investments/models';
import { AppButton } from '../../../components/ui/AppButton';
import { ErrorBanner } from '../../../components/ui/ErrorBanner';
import { compactLabelClass, inputClass } from '../../../components/ui/formStyles';
import { Modal } from '../../../components/ui/Modal';

interface Props {
  /** The loan to edit; omit to create one. */
  loan?: LoanItem;
  onClose: () => void;
  /** Called after saving; the modal is expected to be unmounted. */
  onSaved: () => void;
}

/** Add/edit loan dialog. Mount it only while it is open. */
export function LoanFormModal({ loan, onClose, onSaved }: Props) {
  const { t } = useTranslation();
  const fieldId = useId();
  const isEditing = loan !== undefined;
  const [name, setName] = useState(loan?.name ?? '');
  const [purpose, setPurpose] = useState(loan?.purpose ?? '');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const close = () => {
    if (!saving) {
      onClose();
    }
  };

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();

    if (!name.trim()) {
      setError(t('investments.edit.loanNameRequired'));
      return;
    }

    try {
      setSaving(true);
      setError('');
      const request = { name: name.trim(), purpose: purpose.trim() };
      if (loan) {
        await updateInvestmentsLoan(loan.id, request);
      } else {
        await createInvestmentsLoan(request);
      }
      onSaved();
    } catch (err) {
      setError((err as ApiError).message || t('common.error'));
      setSaving(false);
    }
  };

  return (
    <Modal
      open
      title={isEditing ? t('investments.edit.editLoanTitle') : t('investments.edit.addLoanTitle')}
      onClose={close}
    >
      <form onSubmit={submit} className="space-y-4">
        <div>
          <label htmlFor={`${fieldId}-name`} className={compactLabelClass}>{t('investments.edit.loanNamePlaceholder')}</label>
          <input
            id={`${fieldId}-name`}
            value={name}
            onChange={(event) => setName(event.target.value)}
            placeholder={t('investments.edit.loanNamePlaceholder')}
            className={inputClass}
            disabled={saving}
          />
        </div>
        <div>
          <label htmlFor={`${fieldId}-purpose`} className={compactLabelClass}>{t('investments.edit.loanPurposePlaceholder')}</label>
          <input
            id={`${fieldId}-purpose`}
            value={purpose}
            onChange={(event) => setPurpose(event.target.value)}
            placeholder={t('investments.edit.loanPurposePlaceholder')}
            className={inputClass}
            disabled={saving}
          />
        </div>

        <ErrorBanner message={error} />

        <div className="flex justify-end gap-2">
          <AppButton variant="secondary" type="button" onClick={close} disabled={saving}>
            {t('common.cancel')}
          </AppButton>
          <AppButton variant="primary" type="submit" isLoading={saving} disabled={saving}>
            {isEditing ? t('common.save') : t('common.add')}
          </AppButton>
        </div>
      </form>
    </Modal>
  );
}
