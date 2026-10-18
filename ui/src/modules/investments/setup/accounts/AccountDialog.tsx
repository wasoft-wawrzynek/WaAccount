import { useTranslation } from 'react-i18next';
import type { AccountDto } from '../../../../api/investments/models';
import { AccountForm } from './AccountForm';

interface Props {
  account?: AccountDto;
  onDone: () => void;
  onClose: () => void;
}

export function AccountDialog({ account, onDone, onClose }: Props) {
  const { t } = useTranslation();

  return (
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center p-0 sm:p-4"
      onClick={(e) => { if (e.target === e.currentTarget) onClose(); }}
    >
      <div className="absolute inset-0 bg-black/50 backdrop-blur-sm" onClick={onClose} />
      <div className="relative z-10 w-full sm:max-w-md bg-white dark:bg-dark-900 rounded-t-2xl sm:rounded-2xl shadow-xl overflow-hidden">
        <div className="flex items-center justify-between px-5 pt-5 pb-4 border-b border-light-200 dark:border-dark-700">
          <h3 className="text-lg font-black text-dark-900 dark:text-white">{account ? t('investments.accounts.edit') : t('investments.accounts.create')}</h3>
          <button
            type="button"
            onClick={onClose}
            className="flex items-center justify-center w-8 h-8 rounded-lg text-light-500 hover:text-dark-700 hover:bg-light-100 dark:text-gray-500 dark:hover:text-gray-200 dark:hover:bg-dark-800 transition-colors"
          >
            <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <div className="px-5 py-4 space-y-4 overflow-y-auto max-h-[80vh]">
          <AccountForm account={account} onSaved={onDone} onCancel={onClose} />
        </div>
      </div>
    </div>
  );
}

export default AccountDialog;
