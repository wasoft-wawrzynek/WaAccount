import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { SelfLoanDto } from '../../../../api/investments/models';
import { LoanForm } from './LoanForm';
import { LoanDialog } from './LoanDialog';

interface Props {
  loan: SelfLoanDto;
  onBack: () => void;
  onUpdated?: () => void;
}

export function LoanDetail({ loan, onBack, onUpdated }: Props) {
  const { t } = useTranslation();
  const [editing, setEditing] = useState(false);
  const [showEditDialog, setShowEditDialog] = useState(false);

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button type="button" onClick={onBack} className="rounded-xl border border-light-300 px-4 py-2 text-sm font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">← {t('investments.back')}</button>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-white">{loan.name}</h2>
          <p className={`text-lg font-black tabular-nums ${loan.currentBalance > 0 ? 'text-red-600 dark:text-red-400' : 'text-dark-900 dark:text-white'}`}>{loan.currentBalance}</p>
        </div>
      </div>

      {!editing && (
        <div>
          <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.loans.viewOnlyConfigHint')}</p>
          <div className="pt-4">
            <button type="button" onClick={() => setShowEditDialog(true)} className="rounded-xl bg-dark-900 px-4 py-2 text-sm font-bold text-white dark:bg-primary-500 dark:text-black">{t('common.edit')}</button>
          </div>
        </div>
      )}

      {editing && (
        <LoanForm onSaved={() => { onUpdated?.(); onBack(); }} onCancel={() => setEditing(false)} />
      )}

      {showEditDialog && (
        <LoanDialog loan={loan} onDone={() => { onUpdated?.(); onBack(); }} onClose={() => setShowEditDialog(false)} />
      )}
    </div>
  );
}
