import { useTranslation } from 'react-i18next';
import { BusySpinnerIcon } from './EditorCommon';

interface Props {
  isEditMode: boolean;
  saving: boolean;
  hasUnsavedChanges: boolean;
  onEnterEditMode: () => void;
  onDiscard: () => void;
  onSave: () => void;
}

export function EditorModeActions({
  isEditMode,
  saving,
  hasUnsavedChanges,
  onEnterEditMode,
  onDiscard,
  onSave
}: Props) {
  const { t } = useTranslation();

  if (!isEditMode) {
    return (
      <button
        type="button"
        onClick={onEnterEditMode}
        className="w-10 h-10 rounded-xl border border-primary-600/40 dark:border-primary-500/40 text-dark-700 dark:text-gray-200 hover:border-primary-600/70 dark:hover:border-primary-500/70 hover:bg-primary-500/10 dark:hover:bg-primary-500/10 inline-flex items-center justify-center transition-all"
        aria-label={t('common.edit')}
        title={t('common.edit')}
      >
        <svg className="w-4 h-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
          <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16.862 3.487a2.25 2.25 0 113.182 3.182L8.25 18.463 3 21l2.537-5.25L16.862 3.487z" />
        </svg>
      </button>
    );
  }

  return (
    <div className="flex items-center gap-3">
      <button
        type="button"
        onClick={onDiscard}
        disabled={saving}
        className="px-4 py-2 rounded-xl border border-light-400 dark:border-dark-500 text-sm font-bold text-dark-700 dark:text-gray-300 hover:border-light-500 dark:hover:border-dark-400 transition-all disabled:opacity-50"
      >
        {t('common.discard')}
      </button>
      <button
        type="button"
        onClick={onSave}
        disabled={saving || !hasUnsavedChanges}
        className="px-4 py-2 rounded-xl bg-gradient-to-r from-primary-500 to-primary-400 text-black text-sm font-black hover:from-primary-400 hover:to-primary-500 transition-all disabled:opacity-50 inline-flex items-center gap-2"
      >
        {saving ? (
          <>
            <BusySpinnerIcon />
            <span>{t('common.processing')}</span>
          </>
        ) : (
          <span>{t('common.save')}</span>
        )}
      </button>
    </div>
  );
}