import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { AccountDto } from '../../../../api/investments/models';
import { AccountForm } from './AccountForm';
import { AccountDialog } from './AccountDialog';

interface Props {
  account: AccountDto;
  onBack: () => void;
  onUpdated?: () => void;
}

export function AccountDetail({ account, onBack, onUpdated }: Props) {
  const { t } = useTranslation();
  const [editing, setEditing] = useState(false);
  const [showEditDialog, setShowEditDialog] = useState(false);

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-4">
        <button type="button" onClick={onBack} className="flex items-center gap-2 rounded-xl border border-light-300 px-4 py-2 text-sm font-bold text-dark-700 hover:bg-light-100 dark:border-dark-600 dark:text-gray-300 dark:hover:bg-dark-800">
          ← {t('investments.back')}
        </button>
        <div>
          <h2 className="text-2xl font-black text-dark-900 dark:text-white">{account.name}</h2>
        </div>
      </div>

      {!editing && (
        <div>
          <div className="rounded-lg border border-light-200 bg-white/30 p-5 dark:border-dark-700 dark:bg-dark-900/25">
            <p className="text-sm text-light-500 dark:text-gray-400">{t('investments.accounts.viewOnlyConfigHint')}</p>
            <div className="mt-4">
              <p className="font-bold">{t('investments.accounts.currency')}: {account.currency}</p>
              <p className="mt-1 text-sm text-light-500">{t('investments.accounts.accountType')}: {account.accountType}</p>
            </div>
          </div>
          <div className="pt-4">
            <button type="button" onClick={() => setShowEditDialog(true)} className="rounded-xl bg-dark-900 px-4 py-2 text-sm font-bold text-white dark:bg-primary-500 dark:text-black">{t('common.edit')}</button>
          </div>
        </div>
      )}

      {editing && (
        <AccountForm account={account} onSaved={() => { onUpdated?.(); onBack(); }} onCancel={() => setEditing(false)} />
      )}

      {showEditDialog && (
        <AccountDialog account={account} onDone={() => { onUpdated?.(); onBack(); }} onClose={() => setShowEditDialog(false)} />
      )}
    </div>
  );
}
