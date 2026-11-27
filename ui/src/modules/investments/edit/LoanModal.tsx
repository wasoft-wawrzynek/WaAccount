import type { FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { AppButton } from '../../../components/ui/AppButton';
import { inputClass, compactLabelClass } from '../../../components/ui/formStyles';
import { Modal } from '../../../components/ui/Modal';

interface Props {
  open: boolean;
  saving: boolean;
  isEditing: boolean;
  error: string;
  loanName: string;
  loanPurpose: string;
  onLoanNameChange: (value: string) => void;
  onLoanPurposeChange: (value: string) => void;
  onClose: () => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
}

export function LoanModal({
  open,
  saving,
  isEditing,
  error,
  loanName,
  loanPurpose,
  onLoanNameChange,
  onLoanPurposeChange,
  onClose,
  onSubmit,
}: Props) {
  const { t } = useTranslation();

  return (
    <Modal
      open={open}
      title={isEditing ? t('investments.edit.editLoanTitle') : t('investments.edit.addLoanTitle')}
      onClose={onClose}
    >
      <form onSubmit={onSubmit} className="space-y-4">
        <div>
          <label className={compactLabelClass}>{t('investments.edit.loanNamePlaceholder')}</label>
          <input
            value={loanName}
            onChange={(event) => onLoanNameChange(event.target.value)}
            placeholder={t('investments.edit.loanNamePlaceholder')}
            className={inputClass}
          />
        </div>
        <div>
          <label className={compactLabelClass}>{t('investments.edit.loanPurposePlaceholder')}</label>
          <input
            value={loanPurpose}
            onChange={(event) => onLoanPurposeChange(event.target.value)}
            placeholder={t('investments.edit.loanPurposePlaceholder')}
            className={inputClass}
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
    </Modal>
  );
}
